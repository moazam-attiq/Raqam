using FluentValidation;
using Raqam.Application.Common;
using Raqam.Domain.Debts;

namespace Raqam.Application.Debts;

public class CreateDebtRequestValidator : AbstractValidator<CreateDebtRequest>
{
    public CreateDebtRequestValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.Direction).NotNull().IsInEnum();
        RuleFor(x => x.PersonName).NotEmpty().MaximumLength(Debt.PersonNameMaxLength);
        RuleFor(x => x.OriginalAmount).PositiveAmount();
        RuleFor(x => x.TransactionDate).NotEqual(default(DateOnly));
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.DueDate).NotEqual(default(DateOnly)).When(x => x.DueDate.HasValue);
        RuleFor(x => x.Notes).MaximumLength(Debt.NotesMaxLength);
    }
}

public class UpdateDebtRequestValidator : AbstractValidator<UpdateDebtRequest>
{
    public UpdateDebtRequestValidator()
    {
        RuleFor(x => x.PersonName).NotEmpty().MaximumLength(Debt.PersonNameMaxLength);
        RuleFor(x => x.DueDate).NotEqual(default(DateOnly)).When(x => x.DueDate.HasValue);
        RuleFor(x => x.Notes).MaximumLength(Debt.NotesMaxLength);
    }
}

public class AddDebtRepaymentRequestValidator : AbstractValidator<AddDebtRepaymentRequest>
{
    public AddDebtRepaymentRequestValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.Amount).PositiveAmount();
        RuleFor(x => x.RepaymentDate).NotEqual(default(DateOnly));
        RuleFor(x => x.AccountId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(Debt.NotesMaxLength);
    }
}
