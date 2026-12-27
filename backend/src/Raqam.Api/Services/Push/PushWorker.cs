using Microsoft.Extensions.Options;
using Raqam.Application.Notifications;
using Raqam.Application.PushNotifications;

namespace Raqam.Api.Services.Push;

public sealed class PushWorker(IServiceScopeFactory scopes, IWebPushSender sender, IOptions<WebPushOptions> options,
    TimeProvider clock, ILogger<PushWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.Enabled || !options.Value.WorkerEnabled) return;
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await SweepAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) { logger.LogWarning("Push sweep failed ({ExceptionType}).", ex.GetType().Name); }
            try { await Task.Delay(TimeSpan.FromSeconds(options.Value.IntervalSeconds), clock, stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
        }
    }

    internal async Task SweepAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var repository = scope.ServiceProvider.GetRequiredService<IPushRepository>();
        await using var lease = await repository.TryAcquireSweepAsync(ct);
        if (lease is null) return;
        foreach (var owner in await repository.ListSubscribedOwnersAsync(ct))
        {
            try
            {
                await using var ownerScope = scopes.CreateAsyncScope();
                await ownerScope.ServiceProvider.GetRequiredService<NotificationEvaluator>().RefreshForOwnerAsync(owner, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception ex) { logger.LogWarning("Push notification evaluation failed ({ExceptionType}).", ex.GetType().Name); }
        }
        var now = clock.GetUtcNow().UtcDateTime;
        await repository.EnqueueAsync(now, ct);
        foreach (var delivery in await repository.ListPendingAsync(now, 25, ct))
        {
            now = clock.GetUtcNow().UtcDateTime;
            if (!await repository.RecordAttemptAsync(delivery, now + BrowserPushValidation.RetryDelay(delivery.Attempts + 1), ct)) continue;
            var result = await sender.SendAsync(delivery, ct);
            if (result == PushSendResult.Gone)
                await repository.RemoveSubscriptionAsync(delivery.SubscriptionId, ct);
            else if (result != PushSendResult.Retry || delivery.Attempts + 1 >= BrowserPushValidation.MaxAttempts)
                await repository.CompleteAsync(delivery, clock.GetUtcNow().UtcDateTime, result == PushSendResult.Delivered, ct);
        }
        await repository.PruneAsync(now, ct);
    }
}
