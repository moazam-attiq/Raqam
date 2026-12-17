namespace Raqam.Api.Services.Recurring;

public sealed class RecurringWorkerOptions
{
    public const string SectionName = "RecurringWorker";

    /// <summary>Opt in per host, after the local/production migration has been applied.</summary>
    public bool Enabled { get; set; }

    public int IntervalSeconds { get; set; } = 60;
}
