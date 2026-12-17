using Microsoft.EntityFrameworkCore;
using Raqam.Application.SavingsGoals;
using Raqam.Domain.SavingsGoals;

namespace Raqam.Infrastructure.Persistence.Repositories;

public class SavingsGoalRepository(RaqamDbContext db) : ISavingsGoalRepository
{
    public Task<SavingsGoal?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.SavingsGoals.Include(goal => goal.Contributions)
            .FirstOrDefaultAsync(goal => goal.UserId == userId && goal.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SavingsGoal>> ListAsync(Guid userId, bool includeArchived, CancellationToken cancellationToken) =>
        await db.SavingsGoals.AsNoTracking().Where(goal => goal.UserId == userId && (includeArchived || !goal.IsArchived))
            .Include(goal => goal.Contributions).OrderBy(goal => goal.IsArchived).ThenBy(goal => goal.TargetDate == null)
            .ThenBy(goal => goal.TargetDate).ThenBy(goal => goal.Name).ThenBy(goal => goal.Id).ToListAsync(cancellationToken);

    public void Add(SavingsGoal goal) => db.SavingsGoals.Add(goal);
    public void AddContribution(SavingsContribution entry) => db.SavingsContributions.Add(entry);
}
