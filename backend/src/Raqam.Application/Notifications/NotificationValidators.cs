using FluentValidation;

namespace Raqam.Application.Notifications;

public sealed class NotificationQueryValidator : AbstractValidator<NotificationQuery>
{
    public NotificationQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 100000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class UpdateNotificationPreferencesRequestValidator : AbstractValidator<UpdateNotificationPreferencesRequest>
{
    public UpdateNotificationPreferencesRequestValidator()
    {
        RuleFor(x => x.BudgetWarningEnabled).NotNull();
        RuleFor(x => x.BudgetWarningPercent).NotNull().InclusiveBetween(1, 99);
        RuleFor(x => x.BudgetLimitEnabled).NotNull();
        RuleFor(x => x.RecurringUpcomingEnabled).NotNull();
        RuleFor(x => x.RecurringLeadDays).NotNull().InclusiveBetween(0, 30);
        RuleFor(x => x.DebtDueEnabled).NotNull();
        RuleFor(x => x.DebtLeadDays).NotNull().InclusiveBetween(0, 30);
        RuleFor(x => x.DebtOverdueEnabled).NotNull();
        RuleFor(x => x.SavingsMilestoneEnabled).NotNull();
        RuleFor(x => x.SavingsMilestonePercent).NotNull().InclusiveBetween(1, 99);
    }
}
