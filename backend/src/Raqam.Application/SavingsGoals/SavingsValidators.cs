using FluentValidation;
using Raqam.Application.Common;
using Raqam.Domain.SavingsGoals;

namespace Raqam.Application.SavingsGoals;

public class CreateSavingsGoalRequestValidator : AbstractValidator<CreateSavingsGoalRequest>
{
    public CreateSavingsGoalRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(SavingsGoal.NameMaxLength);
        RuleFor(x => x.TargetAmount).PositiveAmount();
        RuleFor(x => x.TargetDate).NotEqual(default(DateOnly)).When(x => x.TargetDate.HasValue);
        RuleFor(x => x.Notes).MaximumLength(SavingsGoal.NotesMaxLength);
    }
}

public class UpdateSavingsGoalRequestValidator : AbstractValidator<UpdateSavingsGoalRequest>
{
    public UpdateSavingsGoalRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(SavingsGoal.NameMaxLength);
        RuleFor(x => x.TargetAmount).PositiveAmount();
        RuleFor(x => x.TargetDate).NotEqual(default(DateOnly)).When(x => x.TargetDate.HasValue);
        RuleFor(x => x.Notes).MaximumLength(SavingsGoal.NotesMaxLength);
    }
}

public class AddSavingsContributionRequestValidator : AbstractValidator<AddSavingsContributionRequest>
{
    public AddSavingsContributionRequestValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.Amount).PositiveAmount();
        RuleFor(x => x.ContributionDate).NotEqual(default(DateOnly));
        RuleFor(x => x.Notes).MaximumLength(SavingsGoal.NotesMaxLength);
    }
}

public class ReverseSavingsContributionRequestValidator : AbstractValidator<ReverseSavingsContributionRequest>
{
    public ReverseSavingsContributionRequestValidator()
    {
        RuleFor(x => x.RequestId).NotEmpty();
        RuleFor(x => x.ReversalDate).NotEqual(default(DateOnly));
        RuleFor(x => x.Notes).MaximumLength(SavingsGoal.NotesMaxLength);
    }
}
