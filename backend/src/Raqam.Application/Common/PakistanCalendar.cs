namespace Raqam.Application.Common;

/// <summary>Financial due dates use the Pakistan calendar while persisted timestamps remain UTC.</summary>
public static class PakistanCalendar
{
    public static DateOnly Today(TimeProvider clock) =>
        DateOnly.FromDateTime(clock.GetUtcNow().ToOffset(TimeSpan.FromHours(5)).DateTime);
}
