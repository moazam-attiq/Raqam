using FluentValidation;
using Raqam.Domain.Budgets;

namespace Raqam.Application.Reports;

public class ReportQueryValidator : AbstractValidator<ReportQuery>
{
    public ReportQueryValidator()
    {
        RuleFor(x => x.From).GreaterThanOrEqualTo(ReportQuery.MinDate);
        RuleFor(x => x.To).Must((x, to) => to >= x.From && to != default)
            .WithMessage("Choose an end date on or after the start date.");
        RuleFor(x => x.To).Must((x, to) => to.DayNumber - x.From.DayNumber < ReportQuery.MaxDays)
            .WithMessage($"Choose a period of at most {ReportQuery.MaxDays} days.");
        RuleFor(x => x.Grouping).IsInEnum();
        RuleFor(x => x.AccountId).NotEqual(Guid.Empty).When(x => x.AccountId.HasValue);
        RuleFor(x => x.CategoryId).NotEqual(Guid.Empty).When(x => x.CategoryId.HasValue);
    }
}
public class BudgetReportQueryValidator : AbstractValidator<BudgetReportQuery>
{
    public BudgetReportQueryValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(Budget.MinYear, Budget.MaxYear);
        RuleFor(x => x.Month).InclusiveBetween(1, 12);
        RuleFor(x => x.CategoryId).NotEqual(Guid.Empty).When(x => x.CategoryId.HasValue);
    }
}
