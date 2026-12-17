using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Raqam.Domain.Accounts;
using Raqam.Domain.Common;
using Raqam.Domain.Transactions;

namespace Raqam.Domain.Debts;

/// <summary>
/// Receivable (lent) or liability (borrowed). The principal/repayment facts
/// are immutable and every real cash movement is posted through the ledger (D069).
/// </summary>
public class Debt
{
    public const int PersonNameMaxLength = 100;
    public const int NotesMaxLength = 500;

    private readonly List<DebtRepayment> _repayments = [];
    private Debt() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid RequestId { get; private set; }
    /// <summary>Immutable digest of the initial mutable metadata for idempotent creation after later edits.</summary>
    public string CreationMetadataFingerprint { get; private set; } = string.Empty;
    public DebtDirection Direction { get; private set; }
    public string PersonName { get; private set; } = string.Empty;
    public decimal OriginalAmount { get; private set; }
    public DateOnly TransactionDate { get; private set; }
    public Guid AccountId { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public long Revision { get; private set; }
    public uint Version { get; private set; }

    // Repository must load complete history when materializing this aggregate.
    public IReadOnlyCollection<DebtRepayment> Repayments => _repayments.AsReadOnly();
    public decimal RepaidAmount => _repayments.Sum(repayment => repayment.Amount);
    public decimal OutstandingAmount => OriginalAmount - RepaidAmount;
    public DebtStatus Status => OutstandingAmount == 0m ? DebtStatus.Settled : DebtStatus.Outstanding;

    public bool IsOverdue(DateOnly today) => Status == DebtStatus.Outstanding && DueDate is { } due && due < today;
    public bool IsDueToday(DateOnly today) => Status == DebtStatus.Outstanding && DueDate == today;

    /// <summary>Create both the debt and the one principal ledger movement; the application must save both atomically.</summary>
    public static (Debt Debt, Transaction Movement) Create(Guid userId, Guid requestId,
        DebtDirection direction, string? personName, decimal originalAmount, DateOnly transactionDate,
        Account account, DateOnly? dueDate, string? notes, DateTime utcNow)
    {
        Guard.NotEmpty(userId, "Owner");
        Guard.NotEmpty(requestId, "Request ID");
        if (!Enum.IsDefined(direction))
            throw new DomainException("Debt direction is not valid.");
        EnsureUsableAccount(userId, account);

        var debt = new Debt
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            RequestId = requestId,
            Direction = direction,
            OriginalAmount = MoneyRules.EnsurePositiveAmount(originalAmount, "Original amount"),
            TransactionDate = Guard.PostedDate(transactionDate, utcNow, "Transaction date"),
            AccountId = account.Id,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow,
        };
        debt.ApplyDetails(personName, dueDate, notes);
        debt.CreationMetadataFingerprint = MetadataFingerprint(debt.PersonName, debt.DueDate, debt.Notes);
        var movement = Transaction.CreateDebtOrigination(debt, account, utcNow);
        return (debt, movement);
    }

    /// <summary>Compare the original creation input even after editable metadata has changed.</summary>
    public bool MatchesCreation(DebtDirection direction, string? personName, decimal amount,
        DateOnly date, Guid accountId, DateOnly? dueDate, string? notes) =>
        Direction == direction && OriginalAmount == amount && TransactionDate == date && AccountId == accountId
        && CreationMetadataFingerprint == MetadataFingerprint(
            Guard.RequiredText(personName, PersonNameMaxLength, "Person name"),
            Guard.OptionalDate(dueDate, "Due date"), Guard.OptionalText(notes, NotesMaxLength, "Notes"));

    private static string MetadataFingerprint(string person, DateOnly? due, string? notes) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(
            new string?[] { person, due?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), notes })));

    /// <summary>Change metadata only, never rewrite the posted amount, direction, date or account.</summary>
    public void UpdateDetails(string? personName, DateOnly? dueDate, string? notes, DateTime utcNow)
    {
        ApplyDetails(personName, dueDate, notes);
        Touch(utcNow);
    }

    /// <summary>Record a partial or full repayment with one matching ledger movement. The application saves both atomically.</summary>
    public (DebtRepayment Repayment, Transaction Movement) RecordRepayment(
        Guid requestId, decimal amount, DateOnly repaymentDate, Account account, string? notes, DateTime utcNow)
    {
        Guard.NotEmpty(requestId, "Request ID");
        if (_repayments.Any(repayment => repayment.RequestId == requestId))
            throw new DomainException("This repayment request has already been recorded.");
        EnsureUsableAccount(UserId, account);

        var validAmount = MoneyRules.EnsurePositiveAmount(amount, "Repayment amount");
        if (validAmount > OutstandingAmount)
            throw new DomainException("Repayment cannot exceed the outstanding amount.");
        var validDate = Guard.PostedDate(repaymentDate, utcNow, "Repayment date");
        if (validDate < TransactionDate)
            throw new DomainException("Repayment date cannot be before the debt date.");
        var validNotes = Guard.OptionalText(notes, NotesMaxLength, "Notes");

        // Construct everything before changing the aggregate. A failed factory leaves no repayment.
        var repayment = DebtRepayment.Record(this, requestId, validAmount, validDate, account.Id, validNotes, utcNow);
        var movement = Transaction.CreateDebtRepayment(this, repayment, account, utcNow);
        _repayments.Add(repayment);
        Touch(utcNow);
        return (repayment, movement);
    }

    private static void EnsureUsableAccount(Guid userId, Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        if (account.UserId != userId)
            throw new DomainException("Account was not found.");
        if (account.IsArchived)
            throw new DomainException("Cannot use an archived account for a debt movement.");
    }

    private void ApplyDetails(string? personName, DateOnly? dueDate, string? notes)
    {
        var validPerson = Guard.RequiredText(personName, PersonNameMaxLength, "Person name");
        var validDue = Guard.OptionalDate(dueDate, "Due date");
        if (validDue is { } due && due < TransactionDate)
            throw new DomainException("Due date cannot be before the debt date.");
        var validNotes = Guard.OptionalText(notes, NotesMaxLength, "Notes");
        PersonName = validPerson;
        DueDate = validDue;
        Notes = validNotes;
    }

    private void Touch(DateTime utcNow)
    {
        Revision++;
        UpdatedAtUtc = utcNow;
    }
}
