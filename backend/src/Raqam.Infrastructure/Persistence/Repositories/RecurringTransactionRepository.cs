using Microsoft.EntityFrameworkCore;
using Raqam.Application.RecurringTransactions;
using Raqam.Domain.RecurringTransactions;

namespace Raqam.Infrastructure.Persistence.Repositories;

public class RecurringTransactionRepository(RaqamDbContext db) : IRecurringTransactionRepository
{
    public Task<RecurringTransaction?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.RecurringTransactions.FirstOrDefaultAsync(schedule => schedule.UserId == userId && schedule.Id == id, cancellationToken);

    public async Task<IReadOnlyList<RecurringTransaction>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.RecurringTransactions.AsNoTracking()
            .Where(schedule => schedule.UserId == userId)
            .OrderBy(schedule => schedule.NextOccurrenceDate == null)
            .ThenBy(schedule => schedule.NextOccurrenceDate)
            .ThenBy(schedule => schedule.Name)
            .ThenBy(schedule => schedule.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<RecurringCandidate>> ListDueTodayAsync(DateOnly today, CancellationToken cancellationToken) =>
        await db.RecurringTransactions.AsNoTracking()
            .Where(schedule => schedule.Status == RecurringStatus.Active && schedule.NextOccurrenceDate == today)
            // Posting income first lets today's receipts fund today's expenses when possible.
            .OrderBy(schedule => schedule.Type == Raqam.Domain.Transactions.TransactionType.Expense)
            .ThenBy(schedule => schedule.Id)
            .Select(schedule => new RecurringCandidate(schedule.UserId, schedule.Id, schedule.NextOccurrenceDate!.Value))
            .ToListAsync(cancellationToken);

    public void Add(RecurringTransaction schedule) => db.RecurringTransactions.Add(schedule);
}
