using Raqam.Application.RecurringTransactions;
using Xunit;

namespace Raqam.Api.Tests;

public class RecurringClockTests
{
    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public void Pakistan_calendar_rolls_over_at_1900_utc()
    {
        var before = new FixedClock(new DateTimeOffset(2026, 12, 17, 18, 59, 59, TimeSpan.Zero));
        var after = new FixedClock(new DateTimeOffset(2026, 12, 17, 19, 0, 0, TimeSpan.Zero));
        Assert.Equal(new DateOnly(2026, 12, 17), RecurringClock.Today(before));
        Assert.Equal(new DateOnly(2026, 12, 18), RecurringClock.Today(after));
    }
}
