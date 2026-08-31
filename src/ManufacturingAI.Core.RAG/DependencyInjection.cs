using ManufacturingAI.Core.Configuration;
using ManufacturingAI.Core.RAG.Chunking;
using ManufacturingAI.Core.RAG.Memory;
using ManufacturingAI.Core.RAG.Orchestration;
using ManufacturingAI.Core.RAG.Reranking;
using ManufacturingAI.Core.RAG.Retrieval;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ManufacturingAI.Core.RAG;

public static class DependencyInjection
{
    public static IServiceCollection AddCoreRAG(this IServiceCollection services, IConfiguration config)
    {
        services.AddSingleton<IDocumentChunker, SemanticChunker>();
        services.AddScoped<IHybridRetriever, HybridRetriever>();
        services.AddScoped<ILiteRetriever, LiteRetriever>();
        services.AddScoped<IQueryOrchestrator, QueryOrchestrator>();

        // Reranking is a single path for every tenant — no plan gating. Cohere Rerank
        // (cross-encoder, one call for all candidates) does the work; FusionOrderReranker
        // is only the degradation path when the API is unreachable or unconfigured.
        var cohereOptions = new CohereRerankOptions(config["Cohere:ApiKey"] ?? string.Empty);
        services.AddSingleton(cohereOptions);
        services.AddSingleton<FusionOrderReranker>();

        // Authorization is set per request, not here: the key can be the tenant's (saved
        // from Settings -> AI Model) and must be re-read on every call.
        services.AddHttpClient<CohereReranker>(client =>
        {
            client.BaseAddress = new Uri("https://api.cohere.com/");
        });

        services.AddTransient<IReranker>(sp => sp.GetRequiredService<CohereReranker>());

        // Feedback-driven QA memory (per-tenant markdown file injected into prompts)
        services.AddSingleton(config.GetSection("QaMemory").Get<QaMemoryOptions>() ?? new QaMemoryOptions());
        services.AddSingleton<IQaMemoryService, MarkdownQaMemoryService>();

        return services;
    }
}
