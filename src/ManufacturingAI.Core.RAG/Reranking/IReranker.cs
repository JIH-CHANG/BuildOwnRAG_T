using ManufacturingAI.Core.RAG.Retrieval;

namespace ManufacturingAI.Core.RAG.Reranking;

// What the rerank stage actually did with the fused candidates.
//
// Applied distinguishes the two ways the final chunks can come back unchanged:
// the cross-encoder ran and agreed with fusion order, versus it never ran at all
// (no key, or the API failed and we degraded). Analytics needs to tell those
// apart — "rerank changed nothing" and "rerank never happened" look identical in
// the chunk list but mean opposite things.
public readonly record struct RerankOutcome(
    IReadOnlyList<RetrievedChunk> Chunks,
    bool Applied,
    string Reranker);

public interface IReranker
{
    Task<RerankOutcome> RerankAsync(
        string query,
        IEnumerable<RetrievedChunk> chunks,
        int topK = 5,
        CancellationToken ct = default);
}
