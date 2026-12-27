using System.Globalization;
using Raqam.Application.Budgets;
using Raqam.Domain.Debts;
using Raqam.Domain.Notifications;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.SavingsGoals;

namespace Raqam.Application.Notifications;

/// <summary>Pure evaluation of observed state. Stable event keys do not contain mutable names,
/// threshold values, or the refresh time. Historical alerts are never deleted or reset.</summary>
public static class NotificationCandidates
{
    public static IReadOnlyList<Notification> Evaluate(Guid owner, DateOnly today, DateTime now,
        NotificationSettings settings, IReadOnlyList<BudgetResponse> budgets,
        IReadOnlyDictionary<Guid, string> categoryNames, IReadOnlyList<RecurringTransaction> recurring,
        IReadOnlyList<Debt> debts, IReadOnlyList<SavingsGoal> goals)
    {
        settings.Validate();
        var result = new List<Notification>();

        void Add(NotificationType type, string title, string message, Guid id, string slot) =>
            result.Add(Notification.Create(owner, type, title, message, id, $"{type}:{id:N}:{slot}", now));

        foreach (var budget in budgets.Where(b => b.Year == today.Year && b.Month == today.Month))
        {
            var label = budget.CategoryId is { } category ? categoryNames.GetValueOrDefault(category, "Category") : "Overall";
            var month = new DateOnly(budget.Year, budget.Month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            if (settings.BudgetWarningEnabled && budget.PercentUsed >= settings.BudgetWarningPercent)
                Add(NotificationType.BudgetWarning, "Budget warning",
                    $"{label} budget for {month} has reached {settings.BudgetWarningPercent}% of its limit.", budget.Id, "warning");
            if (settings.BudgetLimitEnabled && budget.PercentUsed >= 100m)
                Add(NotificationType.BudgetLimit, "Budget limit reached",
                    $"{label} budget for {month} has reached or exceeded its limit.", budget.Id, "limit");
        }

        if (settings.RecurringUpcomingEnabled)
        {
            foreach (var schedule in recurring.Where(r => r.Status == RecurringStatus.Active && r.UserId == owner))
            {
                if (schedule.NextOccurrenceDate is not { } due || due < today || due.DayNumber - today.DayNumber > settings.RecurringLeadDays)
                    continue;
                Add(NotificationType.RecurringUpcoming, "Recurring transaction upcoming",
                    $"{schedule.Name} is scheduled for {Date(due)}.", schedule.Id, DateKey(due));
            }
        }

        foreach (var debt in debts.Where(d => d.UserId == owner && d.Status == DebtStatus.Outstanding))
        {
            if (debt.DueDate is not { } due) continue;
            var direction = debt.Direction == DebtDirection.Borrowed ? "Payment to" : "Payment from";
            if (due < today)
            {
                if (settings.DebtOverdueEnabled)
                    Add(NotificationType.DebtOverdue, "Debt repayment overdue",
                        $"{direction} {debt.PersonName} was due on {Date(due)}.", debt.Id, DateKey(due));
            }
            else if (settings.DebtDueEnabled && due.DayNumber - today.DayNumber <= settings.DebtLeadDays)
                Add(NotificationType.DebtDue, "Debt repayment due",
                    $"{direction} {debt.PersonName} is due on {Date(due)}.", debt.Id, DateKey(due));
        }

        if (settings.SavingsMilestoneEnabled)
        {
            foreach (var goal in goals.Where(g => g.UserId == owner && !g.IsArchived))
            {
                var saved = goal.SavedAmount;
                if (saved >= goal.TargetAmount * (settings.SavingsMilestonePercent / 100m))
                    Add(NotificationType.SavingsMilestone, "Savings milestone reached",
                        $"{goal.Name} has reached {settings.SavingsMilestonePercent}% of its target.", goal.Id, "milestone");
                if (saved >= goal.TargetAmount)
                    Add(NotificationType.SavingsMilestone, "Savings goal completed",
                        $"{goal.Name} has reached its savings target.", goal.Id, "complete");
            }
        }
        return result;
    }

    private static string Date(DateOnly value) => value.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    private static string DateKey(DateOnly value) => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
