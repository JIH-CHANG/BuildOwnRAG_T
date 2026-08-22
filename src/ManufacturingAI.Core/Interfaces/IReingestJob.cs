namespace ManufacturingAI.Core.Interfaces;

/// <summary>
/// Abstraction over the Hangfire-backed collection-migration job (implemented by
/// ManufacturingAI.Services.Ingest.ReingestJob). Lives in Core so that the query path
/// (ManufacturingAI.Core.RAG, which Services.Ingest itself depends on) can enqueue a
/// migration without a circular project reference — it enqueues against this interface
/// and Hangfire resolves the concrete implementation from DI at execution time.
/// </summary>
public interface IReingestJob
{
    Task MigrateCollectionAsync(Guid tenantId, int newDimensions, CancellationToken ct);
}
