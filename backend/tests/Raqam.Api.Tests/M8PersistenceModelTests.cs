using Microsoft.EntityFrameworkCore;
using Raqam.Domain.Accounts;
using Raqam.Domain.Debts;
using Raqam.Domain.SavingsGoals;
using Raqam.Infrastructure.Persistence;
using Raqam.Infrastructure.Persistence.Repositories;
using Xunit;

namespace Raqam.Api.Tests;

/// <summary>Offline model checks: no connection is opened by these tests.</summary>
public class M8PersistenceModelTests
{
    private static RaqamDbContext Context() => new(new DbContextOptionsBuilder<RaqamDbContext>()
        .UseNpgsql("Host=localhost;Port=1;Database=offline;Username=offline;Password=offline")
        .Options);

    [Fact]
    public void Migration_matches_current_model()
    {
        using var db = Context();
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public void Appending_history_tracks_new_children_and_modified_roots_even_with_fixed_clock()
    {
        using var db = Context();
        var user = Guid.NewGuid();
        var now = new DateTime(2025, 3, 1, 12, 0, 0, DateTimeKind.Utc);
        var date = DateOnly.FromDateTime(now);
        var account = Account.Create(user, "Cash", AccountType.Cash, 1000m, null, now);
        var goal = SavingsGoal.Create(user, "Goal", 500m, null, null, now);
        var (debt, _) = Debt.Create(user, Guid.NewGuid(), DebtDirection.Lent, "Friend", 500m, date, account, null, null, now);

        db.Attach(goal);
        db.Attach(debt);
        db.Attach(account);
        var contribution = goal.AddContribution(Guid.NewGuid(), 50m, date, null, now);
        new SavingsGoalRepository(db).AddContribution(contribution);
        var (repayment, movement) = debt.RecordRepayment(Guid.NewGuid(), 50m, date, account, null, now);
        new DebtRepository(db).AddRepayment(repayment);
        db.Transactions.Add(movement);
        new AccountRepository(db).MarkForConcurrency(account);
        db.ChangeTracker.DetectChanges();

        Assert.Equal(EntityState.Added, db.Entry(contribution).State);
        Assert.Equal(EntityState.Added, db.Entry(repayment).State);
        Assert.Equal(EntityState.Added, db.Entry(movement).State);
        Assert.Equal(EntityState.Modified, db.Entry(goal).State);
        Assert.Equal(EntityState.Modified, db.Entry(debt).State);
        Assert.Equal(EntityState.Modified, db.Entry(account).State);
    }
}
