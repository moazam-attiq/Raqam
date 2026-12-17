using Raqam.Domain.SavingsGoals;

namespace Raqam.Application.SavingsGoals;

public interface ISavingsGoalRepository
{
    /// <summary>Tracked aggregate with complete history, scoped to the owner.</summary>
    Task<SavingsGoal?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<SavingsGoal>> ListAsync(Guid userId, bool includeArchived, CancellationToken cancellationToken);
    void Add(SavingsGoal goal);
    void AddContribution(SavingsContribution entry);
}
