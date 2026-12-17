using Raqam.Domain.Common;
using Raqam.Domain.RecurringTransactions;
using Xunit;

namespace Raqam.Domain.Tests;

public class RecurrenceCalendarTests
{
    [Theory]
    [InlineData("2026-01-31", "2026-02-01", "2026-02-28")]
    [InlineData("2026-01-31", "2026-03-01", "2026-03-31")]
    [InlineData("2026-01-31", "2026-04-01", "2026-04-30")]
    [InlineData("2024-01-31", "2024-02-01", "2024-02-29")]
    [InlineData("2024-02-29", "2025-02-01", "2025-02-28")]
    [InlineData("2026-01-15", "2026-04-16", "2026-05-15")]
    [InlineData("2026-12-31", "2027-01-01", "2027-01-31")]
    [InlineData("2026-01-31", "2026-02-28", "2026-02-28")]
    public void Monthly_dates_keep_the_original_day(string start, string bound, string expected)
    {
        Assert.Equal(DateOnly.Parse(expected), RecurrenceCalendar.OnOrAfter(
            DateOnly.Parse(start), RecurrenceFrequency.Monthly, DateOnly.Parse(bound)));
    }

    [Fact]
    public void February_does_not_shift_March_to_the_28th()
    {
        var anchor = new DateOnly(2026, 1, 31);
        var february = RecurrenceCalendar.After(anchor, RecurrenceFrequency.Monthly, anchor);
        Assert.Equal(new DateOnly(2026, 2, 28), february);
        Assert.Equal(new DateOnly(2026, 3, 31), RecurrenceCalendar.After(anchor, RecurrenceFrequency.Monthly, february!.Value));
    }

    [Theory]
    [InlineData(RecurrenceFrequency.Daily, "2026-11-09", "2026-11-11")]
    [InlineData(RecurrenceFrequency.Weekly, "2026-11-09", "2026-11-11")]
    [InlineData(RecurrenceFrequency.Monthly, "2026-11-09", "2026-11-11")]
    [InlineData(RecurrenceFrequency.Daily, "2026-11-15", "2026-11-15")]
    [InlineData(RecurrenceFrequency.Weekly, "2026-11-15", "2026-11-18")]
    [InlineData(RecurrenceFrequency.Monthly, "2026-11-15", "2026-12-11")]
    public void On_or_after_is_inclusive_and_never_before_start(RecurrenceFrequency frequency, string bound, string expected)
    {
        Assert.Equal(DateOnly.Parse(expected), RecurrenceCalendar.OnOrAfter(
            TestData.Today, frequency, DateOnly.Parse(bound)));
    }

    [Fact]
    public void Can_jump_many_years_without_iterating()
    {
        Assert.Equal(new DateOnly(2100, 2, 28), RecurrenceCalendar.OnOrAfter(
            new DateOnly(2000, 1, 31), RecurrenceFrequency.Monthly, new DateOnly(2100, 2, 1)));
    }

    [Theory]
    [InlineData(RecurrenceFrequency.Daily)]
    [InlineData(RecurrenceFrequency.Weekly)]
    [InlineData(RecurrenceFrequency.Monthly)]
    public void No_date_can_follow_the_calendar_maximum(RecurrenceFrequency frequency)
    {
        Assert.Null(RecurrenceCalendar.After(new DateOnly(2026, 1, 1), frequency, DateOnly.MaxValue));
    }

    [Fact]
    public void Undefined_frequency_is_rejected()
    {
        Assert.Throws<DomainException>(() => RecurrenceCalendar.OnOrAfter(TestData.Today, (RecurrenceFrequency)99, TestData.Today));
    }
}
