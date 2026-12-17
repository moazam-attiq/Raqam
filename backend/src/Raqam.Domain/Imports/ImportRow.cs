using Raqam.Domain.Categories;
using Raqam.Domain.Common;
using Raqam.Domain.Transactions;

namespace Raqam.Domain.Imports;

public enum ImportRowStatus
{
    /// <summary>Stored from the file; no mapping has been applied yet.</summary>
    Pending,

    /// <summary>The header row or a line above it; never imported.</summary>
    Skipped,

    Valid,
    Invalid,

    /// <summary>Looks like a transaction that is already recorded, or a repeat inside the file (D059).</summary>
    PossibleDuplicate,
}

/// <summary>
/// One non-blank line of an uploaded statement (spec §6.2): its raw cells, what the mapping made of it, and the
/// person's choices in the review (include or not, category). Once a transaction is created from it, it no longer changes.
/// </summary>
public class ImportRow
{
    public const int MessageMaxLength = 300;

    // Required by EF Core.
    private ImportRow() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid ImportBatchId { get; private set; }

    /// <summary>The 1-based record number in the file, so it matches the line the person sees.</summary>
    public int RowNumber { get; private set; }

    public string[] RawCells { get; private set; } = [];
    public ImportRowStatus Status { get; private set; }

    /// <summary>Why a row is invalid or a possible duplicate, in plain words.</summary>
    public string? Message { get; private set; }

    public DateOnly? ParsedDate { get; private set; }
    public decimal? ParsedAmount { get; private set; }

    /// <summary>Income or Expense; an import never creates transfers (D056).</summary>
    public TransactionType? ParsedType { get; private set; }

    public string? ParsedDescription { get; private set; }
    public string? ParsedReference { get; private set; }
    public string? DuplicateFingerprint { get; private set; }

    /// <summary>Whether the person wants this row imported. Valid rows start included, possible duplicates do not.</summary>
    public bool Included { get; private set; }

    public Guid? CategoryId { get; private set; }

    /// <summary>The transaction this row became, once the batch is confirmed.</summary>
    public Guid? CreatedTransactionId { get; private set; }

    /// <summary>A valid row or a possible duplicate: the person may include it.</summary>
    public bool IsImportable => Status is ImportRowStatus.Valid or ImportRowStatus.PossibleDuplicate;

    public static ImportRow Create(Guid userId, Guid importBatchId, int rowNumber, IEnumerable<string> cells)
    {
        Guard.NotEmpty(userId, "Owner");
        Guard.NotEmpty(importBatchId, "Import");

        if (rowNumber < 1)
            throw new DomainException("The row number must be 1 or more.");

        return new ImportRow
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            ImportBatchId = importBatchId,
            RowNumber = rowNumber,
            RawCells = cells.ToArray(),
            Status = ImportRowStatus.Pending,
        };
    }

    /// <summary>Marks a line above the data (the header or an account-details line); clears anything parsed earlier.</summary>
    public void Skip()
    {
        EnsureNotImported();
        Reset(ImportRowStatus.Skipped, null);
    }

    /// <summary>Stores what the mapping made of the line. Clears the person's earlier choices, because the numbers may have changed (D059).</summary>
    public void ApplyEvaluation(RowEvaluation evaluation, Guid accountId)
    {
        ArgumentNullException.ThrowIfNull(evaluation);
        EnsureNotImported();

        if (!evaluation.IsValid)
        {
            Reset(ImportRowStatus.Invalid, Truncate(evaluation.Message));
            return;
        }

        Reset(ImportRowStatus.Valid, null);

        ParsedDate = evaluation.Date;
        ParsedAmount = evaluation.Amount;
        ParsedType = evaluation.Type;
        ParsedDescription = evaluation.Description;
        ParsedReference = evaluation.Reference;
        DuplicateFingerprint = ImportFingerprint.Compute(
            accountId, evaluation.Date!.Value, evaluation.Amount!.Value, evaluation.Type!.Value,
            evaluation.Description!, evaluation.Reference);
        Included = true;
    }

    /// <summary>Flags a valid row as a likely repeat. It stays out of the import unless the person includes it.</summary>
    public void MarkPossibleDuplicate(string message)
    {
        EnsureNotImported();

        if (Status != ImportRowStatus.Valid)
            throw new DomainException("Only a valid row can be a possible duplicate.");

        Status = ImportRowStatus.PossibleDuplicate;
        Message = Truncate(message);
        Included = false;
    }

    public void SetIncluded(bool included)
    {
        EnsureNotImported();

        if (included && !IsImportable)
            throw new DomainException($"Row {RowNumber} has a problem and cannot be imported.");

        Included = included && IsImportable;
    }

    public void SetCategory(Category category)
    {
        ArgumentNullException.ThrowIfNull(category);
        EnsureNotImported();

        if (!IsImportable)
            throw new DomainException($"Row {RowNumber} cannot be imported, so it cannot have a category.");

        if (category.UserId != UserId)
            throw new DomainException("Category was not found.");

        if (category.IsArchived)
            throw new DomainException("Cannot use an archived category.");

        if (ParsedType == TransactionType.Income && category.Type != CategoryType.Income)
            throw new DomainException($"Row {RowNumber} is income, so it needs an income category.");

        if (ParsedType == TransactionType.Expense && category.Type != CategoryType.Expense)
            throw new DomainException($"Row {RowNumber} is an expense, so it needs an expense category.");

        CategoryId = category.Id;
    }

    public void ClearCategory()
    {
        EnsureNotImported();
        CategoryId = null;
    }

    public void MarkImported(Guid transactionId)
    {
        Guard.NotEmpty(transactionId, "Transaction");

        if (CreatedTransactionId is not null)
            throw new DomainException($"Row {RowNumber} was already imported.");

        if (!Included || !IsImportable)
            throw new DomainException($"Row {RowNumber} is not approved for import.");

        CreatedTransactionId = transactionId;
    }

    private void Reset(ImportRowStatus status, string? message)
    {
        Status = status;
        Message = message;
        ParsedDate = null;
        ParsedAmount = null;
        ParsedType = null;
        ParsedDescription = null;
        ParsedReference = null;
        DuplicateFingerprint = null;
        Included = false;
        CategoryId = null;
    }

    private void EnsureNotImported()
    {
        if (CreatedTransactionId is not null)
            throw new DomainException($"Row {RowNumber} was already imported.");
    }

    private static string? Truncate(string? message) =>
        message is null ? null : message.Length <= MessageMaxLength ? message : message[..MessageMaxLength];
}
