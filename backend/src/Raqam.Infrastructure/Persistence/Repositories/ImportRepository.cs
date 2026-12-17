using Microsoft.EntityFrameworkCore;
using Raqam.Application.Imports;
using Raqam.Domain.Imports;

namespace Raqam.Infrastructure.Persistence.Repositories;

public class ImportRepository(RaqamDbContext db) : IImportRepository
{
    public Task<ImportBatch?> FindBatchAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.ImportBatches.FirstOrDefaultAsync(b => b.UserId == userId && b.Id == id, cancellationToken);

    public async Task<IReadOnlyList<ImportBatch>> ListBatchesAsync(
        Guid userId, int limit, CancellationToken cancellationToken) =>
        await db.ImportBatches
            .AsNoTracking()
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAtUtc)
            .ThenBy(b => b.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public Task<DateTime?> FindConfirmedAtByHashAsync(
        Guid userId, Guid accountId, string fileHash, Guid exceptBatchId, CancellationToken cancellationToken) =>
        db.ImportBatches
            .AsNoTracking()
            .Where(b => b.UserId == userId
                && b.AccountId == accountId
                && b.FileHash == fileHash
                && b.Id != exceptBatchId
                && b.Status == ImportBatchStatus.Confirmed)
            .OrderByDescending(b => b.ConfirmedAtUtc)
            .Select(b => b.ConfirmedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ImportRow>> GetRowsAsync(
        Guid userId, Guid batchId, CancellationToken cancellationToken) =>
        await db.ImportRows
            .Where(r => r.UserId == userId && r.ImportBatchId == batchId)
            .OrderBy(r => r.RowNumber)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ImportRow>> GetRowsByIdsAsync(
        Guid userId, Guid batchId, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        var wanted = ids.ToArray();

        return await db.ImportRows
            .Where(r => r.UserId == userId && r.ImportBatchId == batchId && wanted.Contains(r.Id))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ImportRow>> GetSampleAsync(
        Guid userId, Guid batchId, int count, CancellationToken cancellationToken) =>
        await db.ImportRows
            .AsNoTracking()
            .Where(r => r.UserId == userId && r.ImportBatchId == batchId)
            .OrderBy(r => r.RowNumber)
            .Take(count)
            .ToListAsync(cancellationToken);

    public async Task<ImportRowPage> SearchRowsAsync(
        Guid userId, Guid batchId, ImportRowQuery filter, CancellationToken cancellationToken)
    {
        var query = db.ImportRows.AsNoTracking().Where(r => r.UserId == userId && r.ImportBatchId == batchId);

        // The header and any lines above it are not data, so they are only reachable by their own status.
        query = filter.Status is { } status
            ? query.Where(r => r.Status == status)
            : query.Where(r => r.Status == ImportRowStatus.Valid
                || r.Status == ImportRowStatus.Invalid
                || r.Status == ImportRowStatus.PossibleDuplicate);

        if (filter.NeedsCategory is { } needs)
        {
            query = needs
                ? query.Where(r => r.Included && r.CategoryId == null)
                : query.Where(r => !(r.Included && r.CategoryId == null));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(r => r.RowNumber)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new ImportRowPage(items, totalCount);
    }

    public async Task<ImportRowCounts> GetCountsAsync(Guid userId, Guid batchId, CancellationToken cancellationToken)
    {
        // One aggregate query, never the rows in memory (spec §6.4, rule 15).
        var counts = await db.ImportRows
            .AsNoTracking()
            .Where(r => r.UserId == userId && r.ImportBatchId == batchId)
            .GroupBy(r => r.ImportBatchId)
            .Select(g => new ImportRowCounts(
                g.Sum(r => r.Status == ImportRowStatus.Valid ? 1 : 0),
                g.Sum(r => r.Status == ImportRowStatus.Invalid ? 1 : 0),
                g.Sum(r => r.Status == ImportRowStatus.PossibleDuplicate ? 1 : 0),
                g.Sum(r => r.Included ? 1 : 0),
                g.Sum(r => r.Included && r.CategoryId == null ? 1 : 0)))
            .SingleOrDefaultAsync(cancellationToken);

        return counts ?? ImportRowCounts.None;
    }

    public Task<AccountImportMapping?> FindSavedMappingAsync(
        Guid userId, Guid accountId, CancellationToken cancellationToken) =>
        db.AccountImportMappings.FirstOrDefaultAsync(
            m => m.UserId == userId && m.AccountId == accountId, cancellationToken);

    public void AddBatch(ImportBatch batch) => db.ImportBatches.Add(batch);

    public void AddRows(IEnumerable<ImportRow> rows) => db.ImportRows.AddRange(rows);

    public void RemoveRows(IEnumerable<ImportRow> rows) => db.ImportRows.RemoveRange(rows);

    public void AddSavedMapping(AccountImportMapping mapping) => db.AccountImportMappings.Add(mapping);
}
