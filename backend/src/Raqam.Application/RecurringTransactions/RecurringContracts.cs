using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;

namespace Raqam.Application.RecurringTransactions;

// No owner id in client payloads. Null enums ensure an omitted field is not the first enum member.
public sealed record CreateRecurringTransactionRequest(
    string? Name,
    TransactionType? Type,
    decimal Amount,
    Guid AccountId,
    Guid CategoryId,
    RecurrenceFrequency? Frequency,
    DateOnly StartDate,
    DateOnly? EndDate);

public sealed record UpdateRecurringTransactionRequest(
    string? Name,
    TransactionType? Type,
    decimal Amount,
    Guid AccountId,
    Guid CategoryId,
    RecurrenceFrequency? Frequency,
    DateOnly StartDate,
    DateOnly? EndDate,
    uint Version);

public sealed record RecurringLifecycleRequest(uint Version);

/// <summary>Explicitly review one date as seen by the user; never accidentally act on the newly advanced date.</summary>
public sealed record ResolveRecurringOccurrenceRequest(DateOnly OccurrenceDate, uint Version);

public sealed record RecurringTransactionResponse(
    Guid Id,
    string Name,
    TransactionType Type,
    decimal Amount,
    Guid AccountId,
    Guid CategoryId,
    RecurrenceFrequency Frequency,
    DateOnly StartDate,
    DateOnly? EndDate,
    DateOnly? NextOccurrenceDate,
    DateOnly? LastResolvedOccurrence,
    DateOnly? LastGeneratedOccurrence,
    RecurringStatus Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    uint Version,
    bool NeedsReview,
    bool DueToday,
    RecurringBlockReason? BlockedReason = null);

/// <summary>Current eligibility snapshot, not a guarantee that a later posting will succeed.</summary>
public enum RecurringBlockReason
{
    AccountUnavailable,
    CategoryUnavailable,
    CategoryMismatch,
    InsufficientBalance,
}

public enum OccurrenceResultStatus
{
    Generated,
    Skipped,
    AlreadyResolved,
    NotDue,
}

/// <summary>Returns the new schedule state. A replay does not create another entry.</summary>
public sealed record RecurringOccurrenceResult(
    OccurrenceResultStatus Status,
    RecurringTransactionResponse Schedule,
    Guid? TransactionId = null);

public static class RecurringMappings
{
    public static RecurringTransactionResponse ToResponse(this RecurringTransaction schedule, DateOnly today, RecurringBlockReason? blockedReason = null) => new(
        schedule.Id, schedule.Name, schedule.Type, schedule.Amount, schedule.AccountId, schedule.CategoryId,
        schedule.Frequency, schedule.StartDate, schedule.EndDate, schedule.NextOccurrenceDate,
        schedule.LastResolvedOccurrence, schedule.LastGeneratedOccurrence, schedule.Status,
        schedule.CreatedAtUtc, schedule.UpdatedAtUtc, schedule.Version,
        schedule.NeedsReview(today), schedule.CanGenerateAutomatically(today), blockedReason);
}
