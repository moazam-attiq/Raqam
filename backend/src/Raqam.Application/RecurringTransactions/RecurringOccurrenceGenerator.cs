using Raqam.Application.Accounts;
using Raqam.Application.Categories;
using Raqam.Application.Common;
using Raqam.Application.Ledger;
using Raqam.Application.Transactions;
using Raqam.Domain.Common;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;

namespace Raqam.Application.RecurringTransactions;

/// <summary>
/// One occurrence per scoped unit of work. Only explicit review can approve a missed date.
/// Saving the transaction and the schedule's watermark together (with the unique occurrence
/// key and xmin) protects against simultaneous or retried requests, even after ledger deletion.
/// </summary>
public class RecurringOccurrenceGenerator(
    IRecurringTransactionRepository schedules,
    IAccountRepository accounts,
    ICategoryRepository categories,
    ITransactionRepository transactions,
    BalanceGuard balanceGuard,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IRecurringOccurrenceProcessor
{
    /// <summary>Called by the authenticated owner's service; owner is not a request field.</summary>
    public async Task<RecurringOccurrenceResult> GenerateApprovedAsync(
        Guid ownerId, Guid id, ResolveRecurringOccurrenceRequest request, CancellationToken cancellationToken)
    {
        var schedule = await FindAsync(ownerId, id, cancellationToken);
        var today = RecurringClock.Today(clock);
        if (AlreadyResolved(schedule, request.OccurrenceDate))
            return Result(OccurrenceResultStatus.AlreadyResolved, schedule, today);

        RecurringTransactionService.EnsureVersion(schedule, request.Version);
        return await GenerateAsync(schedule, request.OccurrenceDate, today, allowMissed: true, cancellationToken);
    }

    public async Task<RecurringOccurrenceResult> SkipApprovedAsync(
        Guid ownerId, Guid id, ResolveRecurringOccurrenceRequest request, CancellationToken cancellationToken)
    {
        var schedule = await FindAsync(ownerId, id, cancellationToken);
        var today = RecurringClock.Today(clock);
        if (AlreadyResolved(schedule, request.OccurrenceDate))
            return Result(OccurrenceResultStatus.AlreadyResolved, schedule, today);

        RecurringTransactionService.EnsureVersion(schedule, request.Version);
        schedule.Skip(request.OccurrenceDate, today, Now());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result(OccurrenceResultStatus.Skipped, schedule, today);
    }

    /// <summary>
    /// Worker entry point. Only a server-originated candidate is passed in. Re-check
    /// status, date and ownership on a fresh tracked schedule, since it may have changed.
    /// </summary>
    public async Task<RecurringOccurrenceResult> GenerateAutomaticallyAsync(
        RecurringCandidate candidate, CancellationToken cancellationToken)
    {
        var schedule = await FindAsync(candidate.UserId, candidate.ScheduleId, cancellationToken);
        var today = RecurringClock.Today(clock);
        if (AlreadyResolved(schedule, candidate.OccurrenceDate))
            return Result(OccurrenceResultStatus.AlreadyResolved, schedule, today);

        if (candidate.OccurrenceDate != today || !schedule.CanGenerateAutomatically(today))
            return Result(OccurrenceResultStatus.NotDue, schedule, today);

        return await GenerateAsync(schedule, candidate.OccurrenceDate, today, allowMissed: false, cancellationToken);
    }

    private async Task<RecurringOccurrenceResult> GenerateAsync(
        RecurringTransaction schedule, DateOnly occurrence, DateOnly today, bool allowMissed,
        CancellationToken cancellationToken)
    {
        // Reject an invalid/stale/future request before reading financial references or
        // modifying the account. The domain checks the same rules when advancing.
        if (schedule.Status != RecurringStatus.Active || schedule.NextOccurrenceDate != occurrence)
            throw new DomainException("This occurrence is not the next active unresolved date.");
        if (occurrence > today)
            throw new DomainException("This occurrence is not due yet.");
        if (occurrence < today && !allowMissed)
            throw new DomainException("Missed occurrences require your approval.");

        var ownerId = schedule.UserId;
        var account = await accounts.FindAsync(ownerId, schedule.AccountId, cancellationToken)
            ?? throw new NotFoundException("Account was not found.");
        var category = await categories.FindAsync(ownerId, schedule.CategoryId, cancellationToken)
            ?? throw new NotFoundException("Category was not found.");

        // The same domain and no-negative-balance checks as manual transactions.
        // Archived references are refused because this is a newly created ledger entry.
        var now = Now();
        var transaction = Transaction.Create(ownerId, schedule.Type, schedule.Amount, occurrence, account,
            null, category, schedule.Name, null, now);
        transaction.AttachToRecurring(schedule, occurrence);
        await balanceGuard.EnsureNotOverdrawnAsync(ownerId,
            [new BalanceChange(account, transaction.SignedEffectOn(account.Id))], cancellationToken);

        schedule.MarkGenerated(occurrence, today, allowMissed, now);
        transactions.Add(transaction);

        // No intermediate save: either both the transaction and resolved date commit, or
        // neither does. A concurrency/unique-key conflict can safely be retried.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result(OccurrenceResultStatus.Generated, schedule, today, transaction.Id);
    }

    private async Task<RecurringTransaction> FindAsync(Guid ownerId, Guid id, CancellationToken cancellationToken) =>
        await schedules.FindAsync(ownerId, id, cancellationToken)
            ?? throw new NotFoundException("Recurring transaction was not found.");

    private static bool AlreadyResolved(RecurringTransaction schedule, DateOnly occurrence) =>
        schedule.LastResolvedOccurrence is { } last && occurrence <= last;

    private static RecurringOccurrenceResult Result(
        OccurrenceResultStatus status, RecurringTransaction schedule, DateOnly today, Guid? transactionId = null) =>
        new(status, schedule.ToResponse(today), transactionId);

    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
