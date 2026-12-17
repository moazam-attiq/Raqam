using Raqam.Domain.RecurringTransactions;

namespace Raqam.Application.RecurringTransactions;

public interface IRecurringTransactionRepository
{
    Task<RecurringTransaction?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<RecurringTransaction>> ListAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// Internal worker only: find active, due-today candidates across owners. Explicitly
    /// excludes missed dates. Only identifiers are returned, not financial details.
    /// </summary>
    Task<IReadOnlyList<RecurringCandidate>> ListDueTodayAsync(DateOnly today, CancellationToken cancellationToken);

    void Add(RecurringTransaction schedule);
}

/// <summary>Server-originated candidate; never accepted as a public request body.</summary>
public sealed record RecurringCandidate(Guid UserId, Guid ScheduleId, DateOnly OccurrenceDate);
