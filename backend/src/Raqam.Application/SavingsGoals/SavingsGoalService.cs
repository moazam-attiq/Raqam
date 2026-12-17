using Raqam.Application.Common;
using Raqam.Domain.SavingsGoals;

namespace Raqam.Application.SavingsGoals;

/// <summary>Virtual allocations only. This service deliberately does not depend on the transaction ledger.</summary>
public class SavingsGoalService(ISavingsGoalRepository goals, IUnitOfWork unitOfWork,
    ICurrentUser currentUser, TimeProvider clock)
{
    public async Task<IReadOnlyList<SavingsGoalResponse>> ListAsync(bool includeArchived, CancellationToken cancellationToken) =>
        (await goals.ListAsync(currentUser.UserId, includeArchived, cancellationToken)).Select(goal => goal.ToResponse()).ToList();

    public async Task<SavingsGoalResponse> GetAsync(Guid id, CancellationToken cancellationToken) =>
        (await FindAsync(id, cancellationToken)).ToResponse();

    public async Task<IReadOnlyList<SavingsContributionResponse>> HistoryAsync(Guid id, CancellationToken cancellationToken)
    {
        var goal = await FindAsync(id, cancellationToken);
        var reversed = goal.Contributions.Where(entry => entry.ReversesContributionId.HasValue)
            .Select(entry => entry.ReversesContributionId!.Value).ToHashSet();
        return goal.Contributions.OrderByDescending(entry => entry.ContributionDate)
            .ThenByDescending(entry => entry.CreatedAtUtc).ThenBy(entry => entry.Id)
            .Select(entry => entry.ToResponse(reversed.Contains(entry.Id))).ToList();
    }

    public async Task<SavingsGoalResponse> CreateAsync(CreateSavingsGoalRequest request, CancellationToken cancellationToken)
    {
        var goal = SavingsGoal.Create(currentUser.UserId, request.Name, request.TargetAmount, request.TargetDate, request.Notes, Now());
        goals.Add(goal);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return goal.ToResponse();
    }

    public async Task<SavingsGoalResponse> UpdateAsync(Guid id, UpdateSavingsGoalRequest request, CancellationToken cancellationToken)
    {
        var goal = await FindAsync(id, cancellationToken);
        EnsureVersion(goal, request.Version);
        goal.Update(request.Name, request.TargetAmount, request.TargetDate, request.Notes, Now());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return goal.ToResponse();
    }

    public async Task<SavingsGoalResponse> ArchiveAsync(Guid id, ArchiveSavingsGoalRequest request, CancellationToken cancellationToken)
    {
        var goal = await FindAsync(id, cancellationToken);
        if (goal.IsArchived)
            return goal.ToResponse();
        EnsureVersion(goal, request.Version);
        goal.Archive(Now());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return goal.ToResponse();
    }

    public async Task<SavingsHistoryResult> AddContributionAsync(Guid id, AddSavingsContributionRequest request, CancellationToken cancellationToken)
    {
        var goal = await FindAsync(id, cancellationToken);
        var existing = goal.Contributions.SingleOrDefault(entry => entry.RequestId == request.RequestId);
        if (existing is not null)
        {
            if (existing.Kind != SavingsContributionKind.Contribution || existing.Amount != request.Amount
                || existing.ContributionDate != request.ContributionDate || existing.Notes != Normalize(request.Notes))
                throw RequestConflict();
            return Result(goal, existing, true);
        }
        EnsureVersion(goal, request.Version);
        var entry = goal.AddContribution(request.RequestId, request.Amount, request.ContributionDate, request.Notes, Now());
        goals.AddContribution(entry);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result(goal, entry, false);
    }

    public async Task<SavingsHistoryResult> ReverseContributionAsync(Guid id, Guid contributionId,
        ReverseSavingsContributionRequest request, CancellationToken cancellationToken)
    {
        var goal = await FindAsync(id, cancellationToken);
        var existing = goal.Contributions.SingleOrDefault(entry => entry.RequestId == request.RequestId);
        if (existing is not null)
        {
            if (existing.Kind != SavingsContributionKind.Reversal || existing.ReversesContributionId != contributionId
                || existing.ContributionDate != request.ReversalDate || existing.Notes != Normalize(request.Notes))
                throw RequestConflict();
            return Result(goal, existing, true);
        }
        EnsureVersion(goal, request.Version);
        // Don't reveal contributions from another goal/owner.
        if (!goal.Contributions.Any(entry => entry.Id == contributionId && entry.Kind == SavingsContributionKind.Contribution))
            throw new NotFoundException("Contribution was not found.");
        var reversal = goal.ReverseContribution(contributionId, request.RequestId, request.ReversalDate, request.Notes, Now());
        goals.AddContribution(reversal);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result(goal, reversal, false);
    }

    private static SavingsHistoryResult Result(SavingsGoal goal, SavingsContribution entry, bool replay) =>
        new(goal.ToResponse(), entry.ToResponse(goal.Contributions.Any(other => other.ReversesContributionId == entry.Id)), replay);

    private async Task<SavingsGoal> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await goals.FindAsync(currentUser.UserId, id, cancellationToken) ?? throw new NotFoundException("Savings goal was not found.");

    private static void EnsureVersion(SavingsGoal goal, uint version)
    {
        if (goal.Version != version)
            throw new ConflictException("This savings goal changed. Reload it and try again.");
    }

    private static ConflictException RequestConflict() => new("This request ID was already used with different savings history data.");
    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
