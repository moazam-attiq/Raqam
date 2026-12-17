using Raqam.Domain.Imports;
using Raqam.Domain.Transactions;

namespace Raqam.Application.Imports;

// No UserId in any request: the owner always comes from ICurrentUser (business rule 5).

/// <summary>An uploaded statement. The controller reads the multipart form into this; the bytes are checked in the Domain reader (D057).</summary>
public sealed record ImportUpload(Guid AccountId, string? FileName, byte[] Content);

/// <summary>
/// Changes to rows picked in the review (D059). <see cref="Included"/> includes or excludes them; <see cref="CategoryId"/>
/// sets one category on all of them (it must fit every row's direction); <see cref="ClearCategory"/> removes it.
/// </summary>
public sealed record UpdateImportRowsRequest(
    IReadOnlyList<Guid> RowIds,
    bool? Included,
    Guid? CategoryId,
    bool ClearCategory);

/// <param name="Status">Only rows with this status; by default every row that was read as data.</param>
/// <param name="NeedsCategory">True for included rows still without a category; false for the rest.</param>
public sealed record ImportRowQuery(
    ImportRowStatus? Status,
    bool? NeedsCategory,
    int Page = 1,
    int PageSize = ImportRowQuery.DefaultPageSize)
{
    public const int DefaultPageSize = 50;
    public const int MaxPageSize = 500;
}

/// <summary>How many rows are in each state, for the review screen's totals.</summary>
public sealed record ImportRowCounts(int Valid, int Invalid, int PossibleDuplicates, int Included, int NeedsCategory)
{
    public static ImportRowCounts None { get; } = new(0, 0, 0, 0, 0);
}

/// <summary>One line of the file as read, shown while choosing columns.</summary>
public sealed record ImportSampleRow(int RowNumber, IReadOnlyList<string> Cells);

/// <summary>A batch in the history list.</summary>
public sealed record ImportBatchSummary(
    Guid Id,
    Guid AccountId,
    string OriginalFileName,
    ImportBatchStatus Status,
    int TotalRows,
    int ImportedRows,
    int DuplicateRows,
    int InvalidRows,
    DateTime CreatedAtUtc,
    DateTime? ConfirmedAtUtc);

/// <summary>
/// One batch with what a screen needs to work on it. While it is open, <see cref="Sample"/> and
/// <see cref="ColumnCount"/> describe the file; <see cref="SuggestedMapping"/> is the account's remembered mapping found
/// in this file (D058); <see cref="Mapping"/> is the one applied. <see cref="Counts"/> appears once a mapping is applied.
/// </summary>
public sealed record ImportBatchResponse(
    Guid Id,
    Guid AccountId,
    string OriginalFileName,
    ImportBatchStatus Status,
    int TotalRows,
    int ImportedRows,
    int DuplicateRows,
    int InvalidRows,
    DateTime CreatedAtUtc,
    DateTime? ConfirmedAtUtc,
    uint Version,
    ImportMapping? Mapping,
    ImportMapping? SuggestedMapping,
    int? GuessedHeaderRow,
    int ColumnCount,
    IReadOnlyList<ImportSampleRow> Sample,
    ImportRowCounts? Counts,
    DateTime? PreviouslyImportedAtUtc,
    IReadOnlyList<string> Warnings);

public sealed record ImportRowResponse(
    Guid Id,
    int RowNumber,
    ImportRowStatus Status,
    string? Message,
    IReadOnlyList<string> RawCells,
    DateOnly? Date,
    decimal? Amount,
    TransactionType? Type,
    string? Description,
    string? Reference,
    bool Included,
    Guid? CategoryId,
    Guid? CreatedTransactionId);

/// <summary>What the screens need to know before an upload: the date layouts and the limits (D057).</summary>
public sealed record ImportOptionsResponse(
    IReadOnlyList<DateFormatOption> DateFormats,
    int MaxFileBytes,
    int MaxRows);

public static class ImportMappings
{
    public static ImportBatchSummary ToSummary(this ImportBatch batch) => new(
        batch.Id,
        batch.AccountId,
        batch.OriginalFileName,
        batch.Status,
        batch.TotalRows,
        batch.ImportedRows,
        batch.DuplicateRows,
        batch.InvalidRows,
        batch.CreatedAtUtc,
        batch.ConfirmedAtUtc);

    public static ImportRowResponse ToResponse(this ImportRow row) => new(
        row.Id,
        row.RowNumber,
        row.Status,
        row.Message,
        row.RawCells,
        row.ParsedDate,
        row.ParsedAmount,
        row.ParsedType,
        row.ParsedDescription,
        row.ParsedReference,
        row.Included,
        row.CategoryId,
        row.CreatedTransactionId);
}
