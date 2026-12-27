using Raqam.Application.Budgets;
using Raqam.Application.Categories;
using Raqam.Application.Common;
using Raqam.Application.Debts;
using Raqam.Application.RecurringTransactions;
using Raqam.Application.SavingsGoals;
using Raqam.Domain.Notifications;

namespace Raqam.Application.Notifications;

public sealed class NotificationEvaluator(INotificationRepository notifications, BudgetService budgets,
    ICategoryRepository categories, IRecurringTransactionRepository recurring, IDebtRepository debts,
    ISavingsGoalRepository savings, TimeProvider clock)
{
    /// <summary>Trusted owner-scoped evaluation from the authenticated request or opted-in background sweep.</summary>
    public async Task<NotificationRefreshResult> RefreshForOwnerAsync(Guid owner, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var today = PakistanCalendar.DateAt(now);
        var settings = await notifications.FindSettingsAsync(owner, ct) ?? NotificationSettings.Default;

        var plans = settings.BudgetWarningEnabled || settings.BudgetLimitEnabled
            ? await budgets.ListForOwnerAsync(owner, new(today.Year, today.Month), ct) : [];
        var names = plans.Count > 0
            ? (await categories.ListAsync(owner, true, null, ct)).ToDictionary(c => c.Id, c => c.Name) : new Dictionary<Guid, string>();
        var schedules = settings.RecurringUpcomingEnabled ? await recurring.ListAsync(owner, ct) : [];
        var outstanding = settings.DebtDueEnabled || settings.DebtOverdueEnabled ? await debts.ListAsync(owner, ct) : [];
        var goals = settings.SavingsMilestoneEnabled ? await savings.ListAsync(owner, false, ct) : [];
        var candidates = NotificationCandidates.Evaluate(owner, today, now.UtcDateTime, settings, plans,
            names, schedules, outstanding, goals);
        var created = await notifications.InsertNewAsync(owner, candidates, ct);
        return new(created, await notifications.CountUnreadAsync(owner, ct));
    }

}
