namespace Raqam.Domain.RecurringTransactions;

/// <summary>Initial schedule frequencies (spec §3.8). Weekly uses the start date's weekday.</summary>
public enum RecurrenceFrequency
{
    Daily,
    Weekly,
    Monthly,
}
