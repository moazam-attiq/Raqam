using Raqam.Application.Common;

namespace Raqam.Application.RecurringTransactions;

/// <summary>Raqam schedules use the Pakistan calendar; persisted timestamps remain UTC (D062).</summary>
public static class RecurringClock
{
    public static DateOnly Today(TimeProvider clock) =>
        PakistanCalendar.Today(clock);
}
