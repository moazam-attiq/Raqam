using Raqam.Domain.Common;

namespace Raqam.Domain.RecurringTransactions;

/// <summary>
/// Date-only schedule arithmetic. Monthly occurrences always use the original anchor day,
/// clamped to the last day of a shorter month, never the previous (possibly clamped) day.
/// The calculation does not walk through previous occurrences, even for years of downtime.
/// </summary>
public static class RecurrenceCalendar
{
    public static DateOnly? OnOrAfter(DateOnly start, RecurrenceFrequency frequency, DateOnly notBefore)
    {
        if (!Enum.IsDefined(frequency))
            throw new DomainException("Recurrence frequency is not valid.");

        if (notBefore <= start)
            return start;

        return frequency switch
        {
            RecurrenceFrequency.Daily => notBefore,
            RecurrenceFrequency.Weekly => WeeklyOnOrAfter(start, notBefore),
            RecurrenceFrequency.Monthly => MonthlyOnOrAfter(start, notBefore),
            _ => throw new DomainException("Recurrence frequency is not valid."),
        };
    }

    /// <summary>The first scheduled date strictly after a given date, keeping the original anchor.</summary>
    public static DateOnly? After(DateOnly start, RecurrenceFrequency frequency, DateOnly date) =>
        date == DateOnly.MaxValue ? null : OnOrAfter(start, frequency, date.AddDays(1));

    private static DateOnly? WeeklyOnOrAfter(DateOnly start, DateOnly notBefore)
    {
        var days = notBefore.DayNumber - start.DayNumber;
        var remaining = (7 - days % 7) % 7;

        return remaining > DateOnly.MaxValue.DayNumber - notBefore.DayNumber
            ? null
            : notBefore.AddDays(remaining);
    }

    private static DateOnly? MonthlyOnOrAfter(DateOnly start, DateOnly notBefore)
    {
        // The original day, not the day of the last generated occurrence, is the anchor.
        var candidate = InMonth(notBefore.Year, notBefore.Month, start.Day);

        if (candidate >= notBefore)
            return candidate;

        if (notBefore.Year == 9999 && notBefore.Month == 12)
            return null;

        var nextMonth = new DateOnly(notBefore.Year, notBefore.Month, 1).AddMonths(1);
        return InMonth(nextMonth.Year, nextMonth.Month, start.Day);
    }

    private static DateOnly InMonth(int year, int month, int day) =>
        new(year, month, Math.Min(day, DateTime.DaysInMonth(year, month)));
}
