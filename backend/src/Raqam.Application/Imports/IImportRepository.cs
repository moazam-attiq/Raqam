using Raqam.Domain.Imports;

namespace Raqam.Application.Imports;

/// <summary>
/// Persistence for imports (D025). Every method takes the owner's id and only ever sees that owner's rows
/// (D026), so a missing result means "not found for this user".
/// </summary>
public interface IImportRepository
{
    /// <summary>The owner's batch, tracked for changes; null if missing or someone else's.</summary>
    Task<ImportBatch?> FindBatchAsync(Guid userId, Guid id, CancellationToken cancellationToken);

    /// <summary>The owner's newest batches first (read-only).</summary>
    Task<IReadOnlyList<ImportBatch>> ListBatchesAsync(Guid userId, int limit, CancellationToken cancellationToken);

    /// <summary>When another batch with the same file hash was last confirmed for this account, or null (D056).</summary>
    Task<DateTime?> FindConfirmedAtByHashAsync(
        Guid userId, Guid accountId, string fileHash, Guid exceptBatchId, CancellationToken cancellationToken);

    /// <summary>Every row of a batch in file order, tracked for changes.</summary>
    Task<IReadOnlyList<ImportRow>> GetRowsAsync(Guid userId, Guid batchId, CancellationToken cancellationToken);

    /// <summary>The listed rows of a batch, tracked for changes; rows that do not exist are simply absent.</summary>
    Task<IReadOnlyList<ImportRow>> GetRowsByIdsAsync(
        Guid userId, Guid batchId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>The first lines of the file (read-only).</summary>
    Task<IReadOnlyList<ImportRow>> GetSampleAsync(Guid userId, Guid batchId, int count, CancellationToken cancellationToken);

    /// <summary>One filtered page of data rows (read-only) plus the total number of matches.</summary>
    Task<ImportRowPage> SearchRowsAsync(
        Guid userId, Guid batchId, ImportRowQuery query, CancellationToken cancellationToken);

    /// <summary>Row totals aggregated in the database.</summary>
    Task<ImportRowCounts> GetCountsAsync(Guid userId, Guid batchId, CancellationToken cancellationToken);

    /// <summary>The account's remembered mapping, tracked for changes; null if none.</summary>
    Task<AccountImportMapping?> FindSavedMappingAsync(Guid userId, Guid accountId, CancellationToken cancellationToken);

    void AddBatch(ImportBatch batch);

    void AddRows(IEnumerable<ImportRow> rows);

    /// <summary>Rows are staging data, not financial history, so a cancelled batch's rows are really deleted (D056).</summary>
    void RemoveRows(IEnumerable<ImportRow> rows);

    void AddSavedMapping(AccountImportMapping mapping);
}

public sealed record ImportRowPage(IReadOnlyList<ImportRow> Items, int TotalCount);
