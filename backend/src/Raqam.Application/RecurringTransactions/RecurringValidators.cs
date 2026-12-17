using FluentValidation;
using Raqam.Application.Common;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;

namespace Raqam.Application.RecurringTransactions;

public class CreateRecurringTransactionRequestValidator : AbstractValidator<CreateRecurringTransactionRequest>
{
    public CreateRecurringTransactionRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(RecurringTransaction.NameMaxLength);
        RuleFor(x => x.Type).NotNull().Must(type => type is TransactionType.Income or TransactionType.Expense)
            .WithMessage("Choose income or expense.");
        RuleFor(x => x.Amount).PositiveAmount();
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Frequency).NotNull().IsInEnum();
        RuleFor(x => x.StartDate).NotEqual(default(DateOnly)).WithMessage("'Start Date' is required.");
        RuleFor(x => x.EndDate).Must((request, end) => end is null || end >= request.StartDate)
            .WithMessage("End date cannot be before the start date.");
    }
}

public class UpdateRecurringTransactionRequestValidator : AbstractValidator<UpdateRecurringTransactionRequest>
{
    public UpdateRecurringTransactionRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(RecurringTransaction.NameMaxLength);
        RuleFor(x => x.Type).NotNull().Must(type => type is TransactionType.Income or TransactionType.Expense)
            .WithMessage("Choose income or expense.");
        RuleFor(x => x.Amount).PositiveAmount();
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.CategoryId).NotEmpty();
        RuleFor(x => x.Frequency).NotNull().IsInEnum();
        RuleFor(x => x.StartDate).NotEqual(default(DateOnly)).WithMessage("'Start Date' is required.");
        RuleFor(x => x.EndDate).Must((request, end) => end is null || end >= request.StartDate)
            .WithMessage("End date cannot be before the start date.");
    }
}

public class ResolveRecurringOccurrenceRequestValidator : AbstractValidator<ResolveRecurringOccurrenceRequest>
{
    public ResolveRecurringOccurrenceRequestValidator()
    {
        RuleFor(x => x.OccurrenceDate).NotEqual(default(DateOnly)).WithMessage("'Occurrence Date' is required.");
    }
}
