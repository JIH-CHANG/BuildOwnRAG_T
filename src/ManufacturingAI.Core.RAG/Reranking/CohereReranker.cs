using ManufacturingAI.Core.RAG.Retrieval;
using ManufacturingAI.Infrastructure.LLM;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace ManufacturingAI.Core.RAG.Reranking;

// The rerank stage for every tenant — a cross-encoder pass over the fused candidates.
// Unlike the bi-encoder that produced the vectors, this scores query and chunk together,
// which is what makes it a real rerank rather than a re-sort of the retrieval signal.
public class CohereReranker(
    HttpClient httpClient,
    LlmRuntimeConfig runtime,
    CohereRerankOptions options,
    FusionOrderReranker fallback,
    ILogger<CohereReranker> logger) : IReranker
{
    private const string Endpoint = "v2/rerank";
    private const string Model = "rerank-v3.5";
    public const string Name = "cohere:" + Model;

    // Chunks scoring below this are noise for the prompt; dropping them keeps
    // context precision up. The top chunk is always kept so the LLM has something
    // to ground on (and the low-confidence warning can still fire downstream).
    private const float MinRelevanceScore = 0.2f;

    public async Task<RerankOutcome> RerankAsync(
        string query,
        IEnumerable<RetrievedChunk> chunks,
        int topK = 5,
        CancellationToken ct = default)
    {
        var chunkList = chunks.ToList();
        if (chunkList.Count == 0)
            return new RerankOutcome([], Applied: false, Reranker: FusionOrderReranker.Name);

        // The tenant's own key (Settings -> AI Model) wins; Cohere:ApiKey from the host
        // config is the fallback. Read per call so a key saved in the UI takes effect on
        // the next query without a restart.
        var apiKey = string.IsNullOrEmpty(runtime.RerankApiKey) ? options.ApiKey : runtime.RerankApiKey;

        // No key anywhere: skip a request that is guaranteed to 401 on every single
        // query. Startup already logged this once, so stay quiet here.
        if (string.IsNullOrWhiteSpace(apiKey))
            return await fallback.RerankAsync(query, chunkList, topK, ct);

        try
        {
            var payload = new RerankRequest(
                Model: Model,
                Query: query,
                Documents: chunkList.Select(c => c.Content).ToList(),
                TopN: topK);

            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, Endpoint)
            {
                Content = JsonContent.Create(payload),
            };
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);

            using var response = await httpClient.SendAsync(httpRequest, ct);
            response.EnsureSuccessStatusCode();

            var body = await response.Content.ReadFromJsonAsync<RerankResponse>(cancellationToken: ct);
            if (body?.Results is not { Count: > 0 })
                return await fallback.RerankAsync(query, chunkList, topK, ct);

            var ordered = body.Results
                .OrderByDescending(r => r.RelevanceScore)
                .Select(r => chunkList[r.Index] with { RerankScore = r.RelevanceScore })
                .ToList();

            var filtered = ordered.Where(c => c.RerankScore >= MinRelevanceScore).ToList();
            var selected = filtered.Count > 0 ? filtered : ordered.Take(1).ToList();
            return new RerankOutcome(selected, Applied: true, Reranker: Name);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Cohere Rerank API failed — degrading to unreranked RRF order");
            return await fallback.RerankAsync(query, chunkList, topK, ct);
        }
    }

    private record RerankRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("query")] string Query,
        [property: JsonPropertyName("documents")] List<string> Documents,
        [property: JsonPropertyName("top_n")] int TopN);

    private record RerankResponse(
        [property: JsonPropertyName("results")] List<RerankResult>? Results);

    private record RerankResult(
        [property: JsonPropertyName("index")] int Index,
        [property: JsonPropertyName("relevance_score")] float RelevanceScore);
}
