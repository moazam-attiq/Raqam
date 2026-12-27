using Microsoft.EntityFrameworkCore;
using Raqam.Application.Common;
using Raqam.Application.PushNotifications;
using Raqam.Domain.PushNotifications;

namespace Raqam.Infrastructure.Persistence.Repositories;

public sealed class PushRepository(RaqamDbContext db) : IPushRepository
{
    private const long SweepLockKey = 7_203_002;
    private const long RegistrationLockSeed = 7_203_003;

    public Task<Guid?> FindForOwnerAsync(Guid owner, string endpointHash, CancellationToken ct) =>
        db.PushSubscriptions.Where(s => s.UserId == owner && s.EndpointHash == endpointHash).Select(s => (Guid?)s.Id).SingleOrDefaultAsync(ct);

    public async Task<Guid> RegisterAsync(Guid owner, string endpointHash, string protectedCredentials, DateTime now, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Bound device count even when several tabs register concurrently.
        await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtextextended({owner.ToString()}, {RegistrationLockSeed}))", ct);
        var existing = await FindForOwnerAsync(owner, endpointHash, ct);
        if (existing is { } id)
        {
            await db.PushSubscriptions.Where(s => s.Id == id && s.UserId == owner)
                .ExecuteUpdateAsync(update => update.SetProperty(s => s.ProtectedCredentials, protectedCredentials)
                    .SetProperty(s => s.UpdatedAtUtc, s => s.UpdatedAtUtc > now ? s.UpdatedAtUtc : now), ct);
            await transaction.CommitAsync(ct);
            return id;
        }
        if (await db.PushSubscriptions.CountAsync(s => s.UserId == owner, ct) >= BrowserPushValidation.MaxDevicesPerOwner)
            throw new ConflictException("The maximum number of push-enabled devices has been reached. Disable an existing device first.");
        var newId = Guid.NewGuid();
        var inserted = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PushSubscriptions" ("Id", "UserId", "EndpointHash", "ProtectedCredentials", "RegisteredAtUtc", "UpdatedAtUtc")
            VALUES ({newId}, {owner}, {endpointHash}, {protectedCredentials}, {now}, {now})
            ON CONFLICT ("EndpointHash") DO NOTHING
            """, ct);
        if (inserted != 1) throw new ConflictException("This browser subscription is already registered. Disable it in the browser and subscribe again.");
        await transaction.CommitAsync(ct);
        return newId;
    }

    public async Task RemoveForOwnerAsync(Guid owner, string endpointHash, CancellationToken ct) =>
        _ = await db.PushSubscriptions.Where(s => s.UserId == owner && s.EndpointHash == endpointHash).ExecuteDeleteAsync(ct);

    public async Task RemoveSubscriptionAsync(Guid subscriptionId, CancellationToken ct) =>
        _ = await db.PushSubscriptions.Where(s => s.Id == subscriptionId).ExecuteDeleteAsync(ct);

    public async Task<IReadOnlyList<Guid>> ListSubscribedOwnersAsync(CancellationToken ct) =>
        await db.PushSubscriptions.Select(s => s.UserId).Distinct().OrderBy(id => id).ToListAsync(ct);

    // Distributed, session-scoped sweep lock. This connection must stay open for the lease lifetime.
    public async Task<IAsyncDisposable?> TryAcquireSweepAsync(CancellationToken ct)
    {
        await db.Database.OpenConnectionAsync(ct);
        try
        {
            var acquired = await db.Database.SqlQuery<bool>($"SELECT pg_try_advisory_lock({SweepLockKey}) AS \"Value\"").SingleAsync(ct);
            if (acquired) return new SweepLease(db);
            await db.Database.CloseConnectionAsync();
            return null;
        }
        catch
        {
            await db.Database.CloseConnectionAsync();
            throw;
        }
    }

    private sealed class SweepLease(RaqamDbContext db) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            try { await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_unlock({SweepLockKey})", CancellationToken.None); }
            finally { await db.Database.CloseConnectionAsync(); }
        }
    }

    // Reconcile from the durable inbox. Never send historical alerts from before opt-in;
    // the composite key makes overlapping sweeps or foreground refreshes safe.
    public async Task EnqueueAsync(DateTime now, CancellationToken ct)
    {
        var cutoff = now - BrowserPushValidation.DeliveryWindow;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PushDeliveries" ("SubscriptionId", "NotificationId", "CreatedAtUtc", "Attempts", "NextAttemptAtUtc")
            SELECT s."Id", n."Id", {now}, 0, {now}
            FROM "PushSubscriptions" s JOIN "Notifications" n ON n."UserId" = s."UserId"
            WHERE n."CreatedAtUtc" >= s."RegisteredAtUtc" AND n."CreatedAtUtc" >= {cutoff} AND n."ReadAtUtc" IS NULL
            ON CONFLICT ("SubscriptionId", "NotificationId") DO NOTHING
            """, ct);
    }

    public async Task<IReadOnlyList<PendingPushDelivery>> ListPendingAsync(DateTime now, int limit, CancellationToken ct)
    {
        var cutoff = now - BrowserPushValidation.DeliveryWindow;
        return await (from delivery in db.PushDeliveries.AsNoTracking()
                      join subscription in db.PushSubscriptions.AsNoTracking() on delivery.SubscriptionId equals subscription.Id
                      join notice in db.Notifications.AsNoTracking() on delivery.NotificationId equals notice.Id
                      where subscription.UserId == notice.UserId && notice.ReadAtUtc == null && notice.CreatedAtUtc >= cutoff
                            && delivery.CompletedAtUtc == null && delivery.Attempts < BrowserPushValidation.MaxAttempts
                            && delivery.NextAttemptAtUtc <= now
                      orderby delivery.NextAttemptAtUtc, delivery.SubscriptionId, delivery.NotificationId
                      select new PendingPushDelivery(delivery.SubscriptionId, delivery.NotificationId, subscription.ProtectedCredentials, delivery.Attempts))
            .Take(limit).ToListAsync(ct);
    }

    public async Task<bool> RecordAttemptAsync(PendingPushDelivery delivery, DateTime nextAttempt, CancellationToken ct) =>
        await db.PushDeliveries.Where(d => d.SubscriptionId == delivery.SubscriptionId && d.NotificationId == delivery.NotificationId
            && d.CompletedAtUtc == null && d.Attempts == delivery.Attempts)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.Attempts, d => d.Attempts + 1)
                .SetProperty(d => d.NextAttemptAtUtc, nextAttempt), ct) == 1;

    public async Task CompleteAsync(PendingPushDelivery delivery, DateTime now, bool delivered, CancellationToken ct) =>
        _ = await db.PushDeliveries.Where(d => d.SubscriptionId == delivery.SubscriptionId && d.NotificationId == delivery.NotificationId
                && d.CompletedAtUtc == null && d.Attempts == delivery.Attempts + 1)
            .ExecuteUpdateAsync(update => update.SetProperty(d => d.CompletedAtUtc, (DateTime?)now)
                .SetProperty(d => d.DeliveredAtUtc, delivered ? (DateTime?)now : null), ct);

    // Keep deduplication records longer than the enqueue window; stale alerts are never replayed.
    public async Task PruneAsync(DateTime now, CancellationToken ct) =>
        _ = await db.PushDeliveries.Where(d => d.CreatedAtUtc < now.AddDays(-7)).ExecuteDeleteAsync(ct);
}
