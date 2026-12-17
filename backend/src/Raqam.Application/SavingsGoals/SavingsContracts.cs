using Raqam.Domain.SavingsGoals;

namespace Raqam.Application.SavingsGoals;

public sealed record CreateSavingsGoalRequest(string? Name, decimal TargetAmount, DateOnly? TargetDate, string? Notes);
public sealed record UpdateSavingsGoalRequest(string? Name, decimal TargetAmount, DateOnly? TargetDate, string? Notes, uint Version);
public sealed record ArchiveSavingsGoalRequest(uint Version);
public sealed record AddSavingsContributionRequest(Guid RequestId, decimal Amount, DateOnly ContributionDate, string? Notes, uint Version);
public sealed record ReverseSavingsContributionRequest(Guid RequestId, DateOnly ReversalDate, string? Notes, uint Version);

public sealed record SavingsGoalResponse(Guid Id, string Name, decimal TargetAmount, DateOnly? TargetDate, string? Notes,
    SavingsGoalStatus Status, decimal SavedAmount, decimal RemainingAmount, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, uint Version);

public sealed record SavingsContributionResponse(Guid Id, Guid RequestId, SavingsContributionKind Kind, decimal Amount,
    DateOnly ContributionDate, string? Notes, Guid? ReversesContributionId, bool IsReversed, DateTime CreatedAtUtc);

public sealed record SavingsHistoryResult(SavingsGoalResponse Goal, SavingsContributionResponse Contribution, bool AlreadyRecorded);

internal static class SavingsMappings
{
    public static SavingsGoalResponse ToResponse(this SavingsGoal goal) =>
        new(goal.Id, goal.Name, goal.TargetAmount, goal.TargetDate, goal.Notes, goal.Status,
            goal.SavedAmount, goal.RemainingAmount, goal.CreatedAtUtc, goal.UpdatedAtUtc, goal.Version);

    public static SavingsContributionResponse ToResponse(this SavingsContribution entry, bool reversed) =>
        new(entry.Id, entry.RequestId, entry.Kind, entry.Amount, entry.ContributionDate, entry.Notes,
            entry.ReversesContributionId, reversed, entry.CreatedAtUtc);
}
