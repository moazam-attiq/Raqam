using FluentValidation;
using Raqam.Application.Reports;
using Raqam.Application.Transactions;

namespace Raqam.Application.Exports;

public class TransactionExportQueryValidator : AbstractValidator<TransactionExportQuery>
{
    public TransactionExportQueryValidator()
    {
        RuleFor(x => x.Format).Must(f => ExportFormats.IsSupported(f)).WithMessage("Choose CSV, XLSX or PDF.");
        RuleFor(x => x).Custom((x, context) =>
        {
            var result = new TransactionQueryValidator().Validate(x.Filter());
            foreach (var error in result.Errors) context.AddFailure(error.PropertyName, error.ErrorMessage);
        });
    }
}

public class ReportExportQueryValidator : AbstractValidator<ReportExportQuery>
{
    public ReportExportQueryValidator()
    {
        RuleFor(x => x.Format).Must(f => ExportFormats.IsSupported(f)).WithMessage("Choose CSV, XLSX or PDF.");
        RuleFor(x => x.Type).Must(t => ReportExportQuery.Types.Contains(t)).WithMessage("Choose a supported report type.");
        RuleFor(x => x).Custom((x, context) =>
        {
            if (x.IsBudget)
            {
                if (x.From != default || x.To != default || x.AccountId.HasValue)
                    context.AddFailure("Type", "Budget reports use a calendar year and month, not a date range or account filter.");
                foreach (var error in new BudgetReportQueryValidator().Validate(x.BudgetFilter()).Errors)
                    context.AddFailure(error.PropertyName, error.ErrorMessage);
            }
            else
            {
                if (x.Year.HasValue || x.Month.HasValue)
                    context.AddFailure("Type", "This report uses From and To rather than a budget year or month.");
                foreach (var error in new ReportQueryValidator().Validate(x.Filter()).Errors)
                    context.AddFailure(error.PropertyName, error.ErrorMessage);
            }
        });
    }
}
