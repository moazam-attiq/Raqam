using Microsoft.Extensions.Options;

namespace Raqam.Api.Services.Recurring;

/// <summary>
/// Immediately sweep on waking, then repeat after each completed sweep. There are no
/// overlapping runs in a host, and multiple hosts remain safe through database idempotency.
/// </summary>
public sealed class RecurringWorker(
    IRecurringScheduleRunner runner,
    IOptions<RecurringWorkerOptions> options,
    TimeProvider clock,
    ILogger<RecurringWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = options.Value;
        if (!settings.Enabled)
            return;

        var interval = TimeSpan.FromSeconds(settings.IntervalSeconds);
        logger.LogInformation("Recurring worker enabled (interval {IntervalSeconds} seconds).", settings.IntervalSeconds);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await runner.RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                // A failed candidate scan (database offline, etc.) should not terminate
                // the worker or API. The next successful sweep only processes today's dates.
                logger.LogWarning("Recurring sweep failed ({ExceptionType}); retrying after the interval.", exception.GetType().Name);
            }

            try
            {
                await Task.Delay(interval, clock, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
        }
    }
}
