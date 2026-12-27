namespace Raqam.Application.Common;

/// <summary>Financial due dates use the Pakistan calendar while persisted timestamps remain UTC.</summary>
public static class PakistanCalendar
{
    public static DateOnly Today(TimeProvider clock) =>
        DateAt(clock.GetUtcNow());

    public static DateOnly DateAt(DateTimeOffset instant) =>
        DateOnly.FromDateTime(instant.ToOffset(TimeSpan.FromHours(5)).DateTime);
}
