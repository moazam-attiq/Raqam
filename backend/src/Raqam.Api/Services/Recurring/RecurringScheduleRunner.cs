using Raqam.Application.Common;
using Raqam.Application.RecurringTransactions;
using Raqam.Domain.Common;

namespace Raqam.Api.Services.Recurring;

public interface IRecurringScheduleRunner
{
    Task<RecurringSweepResult> RunOnceAsync(CancellationToken cancellationToken);
}

public sealed record RecurringSweepResult(
    int Candidates, int Generated, int AlreadyResolved, int NotDue, int Blocked, int Conflicts, int Failed);

/// <summary>
/// One due-today sweep. Query identifiers in their own scope, then create a separate
/// scope (DbContext/unit of work) per occurrence. Never reuse a context after a failed save.
/// </summary>
public sealed class RecurringScheduleRunner(
    IServiceScopeFactory scopeFactory, TimeProvider clock, ILogger<RecurringScheduleRunner> logger) : IRecurringScheduleRunner
{
    public async Task<RecurringSweepResult> RunOnceAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<RecurringCandidate> candidates;
        await using (var queryScope = scopeFactory.CreateAsyncScope())
        {
            var repository = queryScope.ServiceProvider.GetRequiredService<IRecurringTransactionRepository>();
            candidates = await repository.ListDueTodayAsync(RecurringClock.Today(clock), cancellationToken);
        }

        int generated = 0, alreadyResolved = 0, notDue = 0, blocked = 0, conflicts = 0, failed = 0;
        foreach (var candidate in candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await using var generationScope = scopeFactory.CreateAsyncScope();
                var processor = generationScope.ServiceProvider.GetRequiredService<IRecurringOccurrenceProcessor>();
                var result = await processor.GenerateAutomaticallyAsync(candidate, cancellationToken);

                switch (result.Status)
                {
                    case OccurrenceResultStatus.Generated:
                        generated++;
                        break;
                    case OccurrenceResultStatus.AlreadyResolved:
                        alreadyResolved++;
                        break;
                    case OccurrenceResultStatus.NotDue:
                        notDue++;
                        break;
                    default:
                        // Automatic generation is never allowed to skip an occurrence.
                        failed++;
                        logger.LogError("Unexpected result from automatic recurring occurrence processing.");
                        break;
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (DomainException)
            {
                // Insufficient balance, archived reference, etc. Leave the date unresolved.
                // Domain messages can include financial data; do not log them here.
                blocked++;
            }
            catch (NotFoundException)
            {
                blocked++;
            }
            catch (ConflictException)
            {
                // Another request may have posted/edited it. Retry on the next sweep
                // if still due today; the unique key and xmin remain the final authority.
                conflicts++;
            }
            catch (Exception exception)
            {
                failed++;
                // Avoid logging raw exception messages/SQL containing financial information.
                logger.LogError("Recurring occurrence processing failed ({ExceptionType}); it will be reconsidered if still due.",
                    exception.GetType().Name);
            }
        }

        if (candidates.Count > 0)
        {
            logger.LogDebug(
                "Recurring sweep: {Candidates} candidates, {Generated} generated, {AlreadyResolved} already resolved, {NotDue} no longer due, {Blocked} blocked, {Conflicts} conflicts, {Failed} failures",
                candidates.Count, generated, alreadyResolved, notDue, blocked, conflicts, failed);
            if (generated > 0)
                logger.LogInformation("Posted {Count} recurring occurrences.", generated);
        }

        return new(candidates.Count, generated, alreadyResolved, notDue, blocked, conflicts, failed);
    }
}
