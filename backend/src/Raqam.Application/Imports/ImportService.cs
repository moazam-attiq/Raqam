using System.Globalization;
using System.Security.Cryptography;
using Raqam.Application.Accounts;
using Raqam.Application.Categories;
using Raqam.Application.Common;
using Raqam.Application.Ledger;
using Raqam.Application.Transactions;
using Raqam.Domain.Categories;
using Raqam.Domain.Common;
using Raqam.Domain.Imports;
using Raqam.Domain.Transactions;

namespace Raqam.Application.Imports;

/// <summary>
/// CSV import use cases (spec §3.6, D056 to D060): upload, apply a column mapping, review rows, confirm, cancel. The
/// owner is always <see cref="ICurrentUser"/>; a batch, row, account or category that is not the owner's is "not
/// found" (D026). Confirming goes through <see cref="Transaction.Create"/>, the same rules as typing a transaction in.
/// </summary>
public class ImportService(
    IImportRepository imports,
    IAccountRepository accounts,
    ICategoryRepository categories,
    ITransactionRepository transactions,
    BalanceGuard balanceGuard,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider clock)
{
    private const int SampleRowCount = 30;
    private const int HistoryLimit = 100;

    public static ImportOptionsResponse Options() =>
        new(DateFormats.Supported, CsvReader.MaxBytes, CsvReader.MaxRecords - 1);

    public async Task<IReadOnlyList<ImportBatchSummary>> ListAsync(CancellationToken cancellationToken)
    {
        var batches = await imports.ListBatchesAsync(currentUser.UserId, HistoryLimit, cancellationToken);
        return batches.Select(b => b.ToSummary()).ToList();
    }

    public async Task<ImportBatchResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var batch = await FindOrThrowAsync(id, cancellationToken);
        return await RespondAsync(batch, [], cancellationToken);
    }

    public async Task<PagedResult<ImportRowResponse>> ListRowsAsync(
        Guid id, ImportRowQuery query, CancellationToken cancellationToken)
    {
        await FindOrThrowAsync(id, cancellationToken);

        var page = await imports.SearchRowsAsync(currentUser.UserId, id, query, cancellationToken);

        return PagedResult<ImportRowResponse>.Create(
            page.Items.Select(r => r.ToResponse()).ToList(), query.Page, query.PageSize, page.TotalCount);
    }

    /// <summary>
    /// Reads the file and stores every non-blank line as a raw row (D056). Nothing is parsed into transactions yet:
    /// that needs a mapping. A file that cannot be read is refused and nothing is stored.
    /// </summary>
    public async Task<ImportBatchResponse> UploadAsync(ImportUpload upload, CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(currentUser.UserId, upload.AccountId, cancellationToken)
            ?? throw new NotFoundException("Account was not found.");

        var table = CsvReader.Parse(CsvReader.Decode(upload.Content));
        var hash = Convert.ToHexString(SHA256.HashData(upload.Content)).ToLowerInvariant();

        var batch = ImportBatch.Create(currentUser.UserId, account, upload.FileName, hash, Now());

        // The row number is the record's place in the file, so it matches the line the person sees.
        var rows = new List<ImportRow>();
        for (var i = 0; i < table.Records.Count; i++)
        {
            var record = table.Records[i];

            if (record.All(string.IsNullOrWhiteSpace))
                continue;

            rows.Add(ImportRow.Create(currentUser.UserId, batch.Id, i + 1, record));
        }

        if (rows.Count < 2)
            throw new DomainException("The file needs a header row and at least one row of transactions.");

        imports.AddBatch(batch);
        imports.AddRows(rows);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await RespondAsync(batch, [], cancellationToken);
    }

    /// <summary>
    /// Evaluates every row against the mapping and flags likely duplicates (D057, D059). It can be repeated; each run
    /// recomputes the rows, so the person's inclusion and category choices start over.
    /// </summary>
    public async Task<ImportBatchResponse> ApplyMappingAsync(
        Guid id, ImportMapping mapping, CancellationToken cancellationToken)
    {
        var batch = await FindOpenAsync(id, cancellationToken);
        var rows = await imports.GetRowsAsync(currentUser.UserId, id, cancellationToken);

        mapping.EnsureComplete(rows.Max(r => r.RawCells.Length));

        if (rows.All(r => r.RowNumber != mapping.HeaderRow))
            throw new DomainException("The header row is not a line in the file.");

        if (!rows.Any(r => r.RowNumber > mapping.HeaderRow))
            throw new DomainException("There are no rows below the header row.");

        var latestAllowed = DateOnly.FromDateTime(Now()).AddDays(1);

        foreach (var row in rows)
        {
            if (row.RowNumber <= mapping.HeaderRow)
                row.Skip();
            else
                row.ApplyEvaluation(ImportRowEvaluator.Evaluate(row.RawCells, mapping, latestAllowed), batch.AccountId);
        }

        var data = rows.Where(r => r.RowNumber > mapping.HeaderRow).ToList();

        await FlagDuplicatesAsync(batch.AccountId, data, cancellationToken);

        batch.ApplyMapping(
            mapping,
            data.Count,
            data.Count(r => r.Status == ImportRowStatus.Invalid),
            data.Count(r => r.Status == ImportRowStatus.PossibleDuplicate),
            Now());

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await RespondAsync(batch, DateWarnings(data, mapping), cancellationToken);
    }

    /// <summary>Includes, excludes or categorises the chosen rows (D059). All of them change or none do.</summary>
    public async Task<ImportRowCounts> UpdateRowsAsync(
        Guid id, UpdateImportRowsRequest request, CancellationToken cancellationToken)
    {
        var batch = await FindOpenAsync(id, cancellationToken);

        if (batch.Status != ImportBatchStatus.Previewed)
            throw new DomainException("Choose the columns first, then review the rows.");

        var ids = request.RowIds.Distinct().ToArray();
        var rows = await imports.GetRowsByIdsAsync(currentUser.UserId, id, ids, cancellationToken);

        if (rows.Count != ids.Length)
            throw new NotFoundException("One or more rows were not found.");

        Category? category = null;
        if (request.CategoryId is { } categoryId)
        {
            category = await categories.FindAsync(currentUser.UserId, categoryId, cancellationToken)
                ?? throw new NotFoundException("Category was not found.");
        }

        foreach (var row in rows)
        {
            if (request.Included is { } included)
                row.SetIncluded(included);

            if (category is not null)
                row.SetCategory(category);
            else if (request.ClearCategory)
                row.ClearCategory();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await imports.GetCountsAsync(currentUser.UserId, id, cancellationToken);
    }

    /// <summary>
    /// Creates a transaction for every included row, in one save (D060). Confirming a batch that is already confirmed
    /// returns it unchanged. The accounts' balances are checked once for the whole batch (D049).
    /// </summary>
    public async Task<ImportBatchResponse> ConfirmAsync(Guid id, CancellationToken cancellationToken)
    {
        var batch = await FindOrThrowAsync(id, cancellationToken);

        if (batch.Status == ImportBatchStatus.Confirmed)
            return await RespondAsync(batch, [], cancellationToken);

        if (batch.Status == ImportBatchStatus.Cancelled)
            throw new ConflictException("This import was cancelled.");

        if (batch.Status != ImportBatchStatus.Previewed)
            throw new DomainException("Choose the columns and review the rows before confirming.");

        var account = await accounts.FindAsync(currentUser.UserId, batch.AccountId, cancellationToken)
            ?? throw new NotFoundException("Account was not found.");

        var rows = await imports.GetRowsAsync(currentUser.UserId, id, cancellationToken);
        var approved = rows.Where(r => r.Included && r.IsImportable).ToList();

        if (approved.Count == 0)
            throw new DomainException("No rows are selected for import.");

        var uncategorised = approved.Count(r => r.CategoryId is null);
        if (uncategorised > 0)
        {
            throw new DomainException(uncategorised == 1
                ? "1 selected row needs a category."
                : $"{uncategorised} selected rows need a category.");
        }

        var allCategories = (await categories.ListAsync(currentUser.UserId, true, null, cancellationToken))
            .ToDictionary(c => c.Id);

        var now = Now();
        var created = new List<Transaction>(approved.Count);

        foreach (var row in approved)
        {
            if (!allCategories.TryGetValue(row.CategoryId!.Value, out var category))
                throw new NotFoundException("Category was not found.");

            Transaction transaction;
            try
            {
                transaction = Transaction.Create(
                    currentUser.UserId,
                    row.ParsedType!.Value,
                    row.ParsedAmount!.Value,
                    row.ParsedDate!.Value,
                    account,
                    null,
                    category,
                    row.ParsedDescription,
                    null,
                    now);
            }
            catch (DomainException ex)
            {
                throw new DomainException($"Row {row.RowNumber}: {ex.Message}");
            }

            transaction.AttachToImport(batch.Id);
            row.MarkImported(transaction.Id);
            created.Add(transaction);
        }

        // One check for the whole batch: only the final balance matters, not the order of the lines (D060).
        await balanceGuard.EnsureNotOverdrawnAsync(
            created.Select(t => new BalanceChange(account, t.SignedEffectOn(account.Id))), cancellationToken);

        foreach (var transaction in created)
            transactions.Add(transaction);

        await RememberMappingAsync(batch, rows, now, cancellationToken);

        batch.Confirm(created.Count, now);

        // The batch's version (xmin) is what makes a second, simultaneous confirm fail with a conflict (D060).
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await RespondAsync(batch, [], cancellationToken);
    }

    /// <summary>Abandons an open batch and deletes its rows (D056). Cancelling twice is harmless.</summary>
    public async Task<ImportBatchResponse> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var batch = await FindOrThrowAsync(id, cancellationToken);

        if (batch.Status == ImportBatchStatus.Cancelled)
            return await RespondAsync(batch, [], cancellationToken);

        if (batch.Status == ImportBatchStatus.Confirmed)
            throw new ConflictException("An imported statement cannot be cancelled. Edit or delete its transactions instead.");

        var rows = await imports.GetRowsAsync(currentUser.UserId, id, cancellationToken);

        imports.RemoveRows(rows);
        batch.Cancel(Now());
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return await RespondAsync(batch, [], cancellationToken);
    }

    private async Task<ImportBatch> FindOrThrowAsync(Guid id, CancellationToken cancellationToken) =>
        await imports.FindBatchAsync(currentUser.UserId, id, cancellationToken)
            ?? throw new NotFoundException("Import was not found.");

    /// <summary>The batch, provided it can still change: a confirmed or cancelled one is a conflict.</summary>
    private async Task<ImportBatch> FindOpenAsync(Guid id, CancellationToken cancellationToken)
    {
        var batch = await FindOrThrowAsync(id, cancellationToken);

        return batch.Status switch
        {
            ImportBatchStatus.Confirmed => throw new ConflictException("This import was already confirmed."),
            ImportBatchStatus.Cancelled => throw new ConflictException("This import was cancelled."),
            _ => batch,
        };
    }

    /// <summary>
    /// Marks valid rows that look like something already recorded (D059): a transaction on this account with the same
    /// date, amount, type and description, or an earlier row of this file with the same fingerprint.
    /// </summary>
    private async Task FlagDuplicatesAsync(
        Guid accountId, IReadOnlyList<ImportRow> data, CancellationToken cancellationToken)
    {
        var valid = data.Where(r => r.Status == ImportRowStatus.Valid).OrderBy(r => r.RowNumber).ToList();

        if (valid.Count == 0)
            return;

        var from = valid.Min(r => r.ParsedDate!.Value);
        var to = valid.Max(r => r.ParsedDate!.Value);

        var existing = await transactions.GetEntriesForDuplicateCheckAsync(
            currentUser.UserId, accountId, from, to, cancellationToken);

        var known = existing
            .Select(e => (e.Date, e.Amount, e.Type, Description: ImportFingerprint.Normalize(e.Description)))
            .ToHashSet();

        var firstRowOf = new Dictionary<string, int>();

        foreach (var row in valid)
        {
            var key = (row.ParsedDate!.Value, row.ParsedAmount!.Value, row.ParsedType!.Value,
                ImportFingerprint.Normalize(row.ParsedDescription));

            if (known.Contains(key))
            {
                var date = row.ParsedDate.Value.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
                row.MarkPossibleDuplicate($"Looks like a transaction you already recorded on {date}.");
                continue;
            }

            if (firstRowOf.TryGetValue(row.DuplicateFingerprint!, out var first))
            {
                row.MarkPossibleDuplicate($"Same as row {first} in this file.");
                continue;
            }

            firstRowOf[row.DuplicateFingerprint!] = row.RowNumber;
        }
    }

    /// <summary>A warning when the chosen date layout is not the only one that fits the file, so day and month could be swapped.</summary>
    private static IReadOnlyList<string> DateWarnings(IReadOnlyList<ImportRow> data, ImportMapping mapping)
    {
        var column = mapping.DateColumn!.Value;
        var candidates = DateFormats.Candidates(
            data.Select(r => column < r.RawCells.Length ? r.RawCells[column] : null));

        if (candidates.Count > 1 && candidates.Contains(mapping.DateFormat!))
        {
            return
            [
                $"These dates could be read as {string.Join(" or ", candidates.Select(DateFormats.Label))}. Check that the dates below are right.",
            ];
        }

        return [];
    }

    /// <summary>Keeps the mapping that produced this import for the account's next statement (D058).</summary>
    private async Task RememberMappingAsync(
        ImportBatch batch, IReadOnlyList<ImportRow> rows, DateTime now, CancellationToken cancellationToken)
    {
        var mapping = batch.GetMapping();
        var header = rows.FirstOrDefault(r => mapping is not null && r.RowNumber == mapping.HeaderRow);

        if (mapping is null || header is null)
            return;

        var saved = SavedMapping.From(mapping, header.RawCells);
        var existing = await imports.FindSavedMappingAsync(currentUser.UserId, batch.AccountId, cancellationToken);

        if (existing is null)
            imports.AddSavedMapping(AccountImportMapping.Create(currentUser.UserId, batch.AccountId, saved, now));
        else
            existing.Replace(saved, now);
    }

    private async Task<ImportBatchResponse> RespondAsync(
        ImportBatch batch, IReadOnlyList<string> warnings, CancellationToken cancellationToken)
    {
        var open = batch.Status is ImportBatchStatus.Uploaded or ImportBatchStatus.Previewed;

        IReadOnlyList<ImportSampleRow> sample = [];
        ImportMapping? suggested = null;
        int? guessedHeaderRow = null;
        DateTime? previouslyImportedAt = null;
        var columnCount = 0;

        if (open)
        {
            var rows = await imports.GetSampleAsync(currentUser.UserId, batch.Id, SampleRowCount, cancellationToken);
            sample = rows.Select(r => new ImportSampleRow(r.RowNumber, r.RawCells)).ToList();

            if (sample.Count > 0)
            {
                columnCount = sample.Max(r => r.Cells.Count);
                var guess = ImportHeader.Guess(sample.Select(r => r.Cells).ToList());
                guessedHeaderRow = sample[guess - 1].RowNumber;

                if (batch.Status == ImportBatchStatus.Uploaded)
                    suggested = await SuggestMappingAsync(batch.AccountId, sample, guessedHeaderRow.Value, cancellationToken);
            }

            previouslyImportedAt = await imports.FindConfirmedAtByHashAsync(
                currentUser.UserId, batch.AccountId, batch.FileHash, batch.Id, cancellationToken);
        }

        var counts = batch.Status is ImportBatchStatus.Previewed or ImportBatchStatus.Confirmed
            ? await imports.GetCountsAsync(currentUser.UserId, batch.Id, cancellationToken)
            : null;

        return new ImportBatchResponse(
            batch.Id,
            batch.AccountId,
            batch.OriginalFileName,
            batch.Status,
            batch.TotalRows,
            batch.ImportedRows,
            batch.DuplicateRows,
            batch.InvalidRows,
            batch.CreatedAtUtc,
            batch.ConfirmedAtUtc,
            batch.Version,
            batch.GetMapping(),
            suggested,
            guessedHeaderRow,
            columnCount,
            sample,
            counts,
            previouslyImportedAt,
            warnings);
    }

    /// <summary>
    /// The account's remembered mapping found in this file (D058): its remembered header row when that line has the
    /// remembered date column, otherwise the guessed header row. Columns not found are left empty.
    /// </summary>
    private async Task<ImportMapping?> SuggestMappingAsync(
        Guid accountId, IReadOnlyList<ImportSampleRow> sample, int guessedHeaderRow, CancellationToken cancellationToken)
    {
        var saved = (await imports.FindSavedMappingAsync(currentUser.UserId, accountId, cancellationToken))?.GetMapping();

        if (saved is null)
            return null;

        var header =
            sample.FirstOrDefault(r => r.RowNumber == saved.HeaderRow && HasColumn(r.Cells, saved.DateColumn))
            ?? sample.FirstOrDefault(r => r.RowNumber == guessedHeaderRow);

        if (header is null)
            return null;

        return saved.Resolve(header.Cells) with { HeaderRow = header.RowNumber };
    }

    private static bool HasColumn(IReadOnlyList<string> cells, string? name) =>
        !string.IsNullOrWhiteSpace(name)
        && cells.Any(cell => string.Equals(cell.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
