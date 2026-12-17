namespace Raqam.Application.RecurringTransactions;

/// <summary>Internal automatic generation, for a server-selected due-today candidate only.</summary>
public interface IRecurringOccurrenceProcessor
{
    Task<RecurringOccurrenceResult> GenerateAutomaticallyAsync(RecurringCandidate candidate, CancellationToken cancellationToken);
}
