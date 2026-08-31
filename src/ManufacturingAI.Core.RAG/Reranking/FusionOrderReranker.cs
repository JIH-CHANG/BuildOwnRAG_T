using ManufacturingAI.Core.RAG.Retrieval;

namespace ManufacturingAI.Core.RAG.Reranking;

// Degradation path only — this does NOT rerank. It keeps the hybrid RRF order
// (FusionScore) the retriever already produced and takes the top K.
//
// Deliberately not a cosine reranker: RetrievedChunk.VectorScore *is* the query-chunk
// cosine under the tenant's embedding model, so re-deriving it would reproduce the same
// numbers and merely undo the BM25 signal RRF just fused in. A real rerank needs a
// different model than the bi-encoder that built the vectors — that is CohereReranker's
// job, and this type is what runs when that call is unavailable.
//
// VectorScore is exposed as RerankScore so the downstream confidence formula still has
// an absolute 0-1 relevance measure to work with. Note this is a *different* scale from
// Cohere's relevance_score, so confidence values are not comparable across the two paths.
public class FusionOrderReranker : IReranker
{
    public const string Name = "fusion-order";

    public Task<RerankOutcome> RerankAsync(
        string query,
        IEnumerable<RetrievedChunk> chunks,
        int topK = 5,
        CancellationToken ct = default)
    {
        var result = chunks
            .OrderByDescending(c => c.FusionScore)
            .Take(topK)
            .Select(c => c with { RerankScore = c.VectorScore })
            .ToList();

        return Task.FromResult(new RerankOutcome(result, Applied: false, Reranker: Name));
    }
}
