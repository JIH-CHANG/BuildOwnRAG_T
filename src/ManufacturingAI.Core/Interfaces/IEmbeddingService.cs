namespace ManufacturingAI.Core.Interfaces;

public interface IEmbeddingService
{
    int Dimensions { get; }

    /// <summary>
    /// Identity of the embedding model actually in use (e.g. "text-embedding-3-small").
    /// The provider router prefixes this with the resolved provider key
    /// (e.g. "openai:text-embedding-3-small") and that combined signature is recorded per
    /// tenant alongside EmbeddingDimensions, so that swapping to a *different* model that
    /// happens to produce the same dimension still triggers a re-index — vectors from two
    /// different models are not comparable even when their dimensions match.
    /// </summary>
    string ModelSignature { get; }

    Task<float[]> EmbedAsync(string text, CancellationToken ct = default);
    Task<IEnumerable<float[]>> EmbedBatchAsync(IEnumerable<string> texts, CancellationToken ct = default);
}
