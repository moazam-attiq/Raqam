using Raqam.Domain.Accounts;
using Raqam.Domain.Categories;
using Raqam.Domain.Common;
using Raqam.Domain.Transactions;

namespace Raqam.Domain.RecurringTransactions;

/// <summary>
/// A template, not a ledger entry. The next occurrence is the oldest unresolved date;
/// generated and explicitly skipped dates advance a monotonic watermark. Generation
/// must save that advance and the new ledger entry in one transaction (D062–D064).
/// </summary>
public class RecurringTransaction
{
    public const int NameMaxLength = Transaction.DescriptionMaxLength;

    // Required by EF Core.
    private RecurringTransaction() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public TransactionType Type { get; private set; }
    public decimal Amount { get; private set; }
    public Guid AccountId { get; private set; }
    public Guid CategoryId { get; private set; }
    public RecurrenceFrequency Frequency { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public DateOnly? NextOccurrenceDate { get; private set; }
    public DateOnly? LastResolvedOccurrence { get; private set; }
    public DateOnly? LastGeneratedOccurrence { get; private set; }
    public RecurringStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    public uint Version { get; private set; }

    public static RecurringTransaction Create(
        Guid userId, string? name, TransactionType type, decimal amount,
        Account account, Category category, RecurrenceFrequency frequency,
        DateOnly startDate, DateOnly? endDate, DateTime utcNow)
    {
        Guard.NotEmpty(userId, "Owner");

        var schedule = new RecurringTransaction
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Status = RecurringStatus.Active,
            CreatedAtUtc = utcNow,
        };

        schedule.Apply(name, type, amount, account, category, frequency, startDate, endDate, utcNow);
        return schedule;
    }

    /// <summary>
    /// Edits the template and unresolved cadence only. A previously resolved date can never
    /// be generated again, even if the start date or frequency is changed.
    /// </summary>
    public void Update(
        string? name, TransactionType type, decimal amount,
        Account account, Category category, RecurrenceFrequency frequency,
        DateOnly startDate, DateOnly? endDate, DateTime utcNow)
    {
        EnsureOpen();
        Apply(name, type, amount, account, category, frequency, startDate, endDate, utcNow);
    }

    public bool CanGenerateAutomatically(DateOnly today) =>
        Status == RecurringStatus.Active && NextOccurrenceDate == today;

    public bool NeedsReview(DateOnly today) =>
        Status == RecurringStatus.Active && NextOccurrenceDate is { } next && next < today;

    public void Pause(DateTime utcNow)
    {
        EnsureOpen();
        if (Status == RecurringStatus.Paused)
            return;

        Status = RecurringStatus.Paused;
        UpdatedAtUtc = utcNow;
    }

    /// <summary>Resuming does not post or discard dates that accumulated during the pause.</summary>
    public void Resume(DateTime utcNow)
    {
        EnsureOpen();
        if (Status == RecurringStatus.Active)
            return;

        Status = RecurringStatus.Active;
        UpdatedAtUtc = utcNow;
    }

    public void Cancel(DateTime utcNow)
    {
        if (Status == RecurringStatus.Cancelled)
            return;

        EnsureOpen();
        Status = RecurringStatus.Cancelled;
        NextOccurrenceDate = null;
        UpdatedAtUtc = utcNow;
    }

    /// <summary>
    /// Record a generated occurrence. The caller must create the matching transaction
    /// through normal ledger rules before saving; automatic workers must pass false for
    /// allowMissed, and only explicit owner review may pass true.
    /// </summary>
    public void MarkGenerated(DateOnly occurrence, DateOnly today, bool allowMissed, DateTime utcNow)
    {
        EnsureResolvable(occurrence, today);
        if (occurrence < today && !allowMissed)
            throw new DomainException("Missed occurrences require your approval.");

        LastGeneratedOccurrence = occurrence;
        Advance(occurrence, utcNow);
    }

    /// <summary>Explicitly dismisses a due occurrence without creating a ledger entry.</summary>
    public void Skip(DateOnly occurrence, DateOnly today, DateTime utcNow)
    {
        EnsureResolvable(occurrence, today);
        Advance(occurrence, utcNow);
    }

    private void Apply(
        string? name, TransactionType type, decimal amount,
        Account account, Category category, RecurrenceFrequency frequency,
        DateOnly startDate, DateOnly? endDate, DateTime utcNow)
    {
        var validName = Guard.RequiredText(name, NameMaxLength, "Schedule name");
        var validAmount = MoneyRules.EnsurePositiveAmount(amount);

        if (type is not (TransactionType.Income or TransactionType.Expense))
            throw new DomainException("Recurring transactions must be income or expense.");
        if (!Enum.IsDefined(frequency))
            throw new DomainException("Recurrence frequency is not valid.");
        if (startDate == default)
            throw new DomainException("Start date is required.");
        if (endDate is { } end && end < startDate)
            throw new DomainException("End date cannot be before the start date.");

        if (account.UserId != UserId)
            throw new DomainException("Account was not found.");
        if (category.UserId != UserId)
            throw new DomainException("Category was not found.");
        if (account.IsArchived)
            throw new DomainException("Cannot use an archived account for a recurring transaction.");
        if (category.IsArchived)
            throw new DomainException("Cannot use an archived category for a recurring transaction.");
        if (category.Type != (type == TransactionType.Income ? CategoryType.Income : CategoryType.Expense))
            throw new DomainException("The category must match the transaction type.");

        // Compute and validate before changing any fields (a refused edit leaves the entity unchanged).
        DateOnly? next = LastResolvedOccurrence is { } resolved
            ? RecurrenceCalendar.After(startDate, frequency, resolved)
            : startDate;

        if (endDate is { } limit && next is { } upcoming && upcoming > limit)
            next = null;

        Name = validName;
        Type = type;
        Amount = validAmount;
        AccountId = account.Id;
        CategoryId = category.Id;
        Frequency = frequency;
        StartDate = startDate;
        EndDate = endDate;
        NextOccurrenceDate = next;
        if (next is null)
            Status = RecurringStatus.Completed;
        UpdatedAtUtc = utcNow;
    }

    private void EnsureResolvable(DateOnly occurrence, DateOnly today)
    {
        if (Status != RecurringStatus.Active)
            throw new DomainException("Only an active recurring transaction can resolve an occurrence.");
        if (NextOccurrenceDate != occurrence)
            throw new DomainException("This occurrence is not the next unresolved date.");
        if (occurrence > today)
            throw new DomainException("This occurrence is not due yet.");
    }

    private void Advance(DateOnly occurrence, DateTime utcNow)
    {
        LastResolvedOccurrence = occurrence;
        var next = RecurrenceCalendar.After(StartDate, Frequency, occurrence);
        if (EndDate is { } end && next is { } upcoming && upcoming > end)
            next = null;

        NextOccurrenceDate = next;
        if (next is null)
            Status = RecurringStatus.Completed;

        UpdatedAtUtc = utcNow;
    }

    private void EnsureOpen()
    {
        if (Status is RecurringStatus.Completed or RecurringStatus.Cancelled)
            throw new DomainException("This recurring transaction is closed.");
    }
}
