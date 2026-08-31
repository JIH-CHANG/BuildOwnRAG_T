namespace ManufacturingAI.Core.RAG.Reranking;

// Cohere Rerank credentials. Unlike tenant LLM/embedding keys (stored per tenant and
// encrypted at rest), this one is host-level: a single key serves the whole deployment.
public sealed record CohereRerankOptions(string ApiKey)
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);
}
