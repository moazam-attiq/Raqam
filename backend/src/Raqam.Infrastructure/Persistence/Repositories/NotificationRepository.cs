using Microsoft.EntityFrameworkCore;
using Raqam.Application.Notifications;
using Raqam.Domain.Notifications;

namespace Raqam.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository(RaqamDbContext db) : INotificationRepository
{
    public async Task<NotificationPage> ListAsync(Guid owner, NotificationQuery query, CancellationToken ct)
    {
        var owned = db.Notifications.AsNoTracking().Where(n => n.UserId == owner);
        var unread = await owned.CountAsync(n => n.ReadAtUtc == null, ct);
        var filtered = query.UnreadOnly ? owned.Where(n => n.ReadAtUtc == null) : owned;
        var count = query.UnreadOnly ? unread : await filtered.CountAsync(ct);
        var items = await filtered.OrderByDescending(n => n.CreatedAtUtc).ThenByDescending(n => n.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToListAsync(ct);
        return new(items.Select(NotificationResponse.From).ToList(), query.Page, query.PageSize,
            count, (int)Math.Ceiling(count / (double)query.PageSize), unread);
    }

    public Task<int> CountUnreadAsync(Guid owner, CancellationToken ct) =>
        db.Notifications.CountAsync(n => n.UserId == owner && n.ReadAtUtc == null, ct);

    public async Task<int> InsertNewAsync(Guid owner, IReadOnlyList<Notification> candidates, CancellationToken ct)
    {
        if (candidates.Count == 0) return 0;
        if (candidates.Any(n => n.UserId != owner))
            throw new InvalidOperationException("Notification candidate owner mismatch.");

        // The pre-check skips existing rows on routine refresh. The unique index and
        // ON CONFLICT—not the pre-check—guarantee concurrent requests cannot duplicate an event.
        var keys = candidates.Select(n => n.DeduplicationKey).Distinct().ToArray();
        var existing = (await db.Notifications.Where(n => n.UserId == owner && keys.Contains(n.DeduplicationKey))
            .Select(n => n.DeduplicationKey).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
        var pending = candidates.Where(n => !existing.Contains(n.DeduplicationKey))
            .DistinctBy(n => n.DeduplicationKey).OrderBy(n => n.DeduplicationKey, StringComparer.Ordinal).ToList();
        if (pending.Count == 0) return 0;

        // Stable insert ordering avoids lock cycles when two refreshes overlap.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var inserted = 0;
        foreach (var candidate in pending)
        {
            inserted += await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Notifications" ("Id", "UserId", "Type", "Title", "Message", "RelatedEntityId", "DeduplicationKey", "CreatedAtUtc")
                VALUES ({candidate.Id}, {owner}, {candidate.Type.ToString()}, {candidate.Title}, {candidate.Message},
                        {candidate.RelatedEntityId}, {candidate.DeduplicationKey}, {candidate.CreatedAtUtc})
                ON CONFLICT ("UserId", "DeduplicationKey") DO NOTHING
                """, ct);
        }
        await transaction.CommitAsync(ct);
        return inserted;
    }

    public async Task<bool> MarkReadAsync(Guid owner, Guid id, DateTime now, CancellationToken ct) =>
        await db.Notifications.Where(n => n.UserId == owner && n.Id == id)
            .ExecuteUpdateAsync(update => update.SetProperty(n => n.ReadAtUtc,
                n => n.ReadAtUtc ?? (n.CreatedAtUtc > now ? n.CreatedAtUtc : now)), ct) > 0;

    public async Task MarkAllReadAsync(Guid owner, DateTime now, CancellationToken ct) =>
        _ = await db.Notifications.Where(n => n.UserId == owner && n.ReadAtUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(n => n.ReadAtUtc,
                n => (DateTime?)(n.CreatedAtUtc > now ? n.CreatedAtUtc : now)), ct);

    public async Task<NotificationSettings?> FindSettingsAsync(Guid owner, CancellationToken ct) =>
        (await db.NotificationPreferences.AsNoTracking().SingleOrDefaultAsync(p => p.UserId == owner, ct))?.ToSettings();

    public async Task SaveSettingsAsync(Guid owner, NotificationSettings settings, DateTime now, CancellationToken ct)
    {
        settings.Validate();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "NotificationPreferences" ("UserId", "BudgetWarningEnabled", "BudgetWarningPercent",
                "BudgetLimitEnabled", "RecurringUpcomingEnabled", "RecurringLeadDays", "DebtDueEnabled",
                "DebtLeadDays", "DebtOverdueEnabled", "SavingsMilestoneEnabled", "SavingsMilestonePercent",
                "CreatedAtUtc", "UpdatedAtUtc")
            VALUES ({owner}, {settings.BudgetWarningEnabled}, {settings.BudgetWarningPercent},
                {settings.BudgetLimitEnabled}, {settings.RecurringUpcomingEnabled}, {settings.RecurringLeadDays},
                {settings.DebtDueEnabled}, {settings.DebtLeadDays}, {settings.DebtOverdueEnabled},
                {settings.SavingsMilestoneEnabled}, {settings.SavingsMilestonePercent}, {now}, {now})
            ON CONFLICT ("UserId") DO UPDATE SET
                "BudgetWarningEnabled" = EXCLUDED."BudgetWarningEnabled",
                "BudgetWarningPercent" = EXCLUDED."BudgetWarningPercent",
                "BudgetLimitEnabled" = EXCLUDED."BudgetLimitEnabled",
                "RecurringUpcomingEnabled" = EXCLUDED."RecurringUpcomingEnabled",
                "RecurringLeadDays" = EXCLUDED."RecurringLeadDays",
                "DebtDueEnabled" = EXCLUDED."DebtDueEnabled",
                "DebtLeadDays" = EXCLUDED."DebtLeadDays",
                "DebtOverdueEnabled" = EXCLUDED."DebtOverdueEnabled",
                "SavingsMilestoneEnabled" = EXCLUDED."SavingsMilestoneEnabled",
                "SavingsMilestonePercent" = EXCLUDED."SavingsMilestonePercent",
                "UpdatedAtUtc" = GREATEST("NotificationPreferences"."UpdatedAtUtc", EXCLUDED."UpdatedAtUtc")
            """, ct);
    }
}
