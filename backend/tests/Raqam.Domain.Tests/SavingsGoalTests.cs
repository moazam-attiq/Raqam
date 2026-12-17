using Raqam.Domain.Common;
using Raqam.Domain.SavingsGoals;
using Xunit;

namespace Raqam.Domain.Tests;

public class SavingsGoalTests
{
    private readonly Guid _userId = TestData.NewUserId();

    private SavingsGoal Create(decimal target = 1000m, string? name = "Emergency fund") =>
        SavingsGoal.Create(_userId, name, target, TestData.Today.AddMonths(1), "  Keep separate  ", TestData.Now);

    [Fact]
    public void New_goal_trims_metadata_and_starts_with_zero_virtual_savings()
    {
        var goal = Create(name: " Emergency fund ");

        Assert.NotEqual(Guid.Empty, goal.Id);
        Assert.Equal(_userId, goal.UserId);
        Assert.Equal("Emergency fund", goal.Name);
        Assert.Equal(1000m, goal.TargetAmount);
        Assert.Equal(TestData.Today.AddMonths(1), goal.TargetDate);
        Assert.Equal("Keep separate", goal.Notes);
        Assert.Equal(0m, goal.SavedAmount);
        Assert.Equal(1000m, goal.RemainingAmount);
        Assert.Equal(SavingsGoalStatus.Active, goal.Status);
        Assert.Empty(goal.Contributions);
        Assert.Equal(TestData.Now, goal.CreatedAtUtc);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("10.001")]
    [InlineData("10000000000000000")]
    public void Invalid_target_amounts_are_refused(string amount)
    {
        Assert.Throws<DomainException>(() => Create(TestData.Amount(amount)));
    }

    [Fact]
    public void Invalid_name_owner_notes_and_target_date_are_refused()
    {
        Assert.Throws<DomainException>(() => Create(name: "   "));
        Assert.Throws<DomainException>(() => Create(name: new string('a', SavingsGoal.NameMaxLength + 1)));
        Assert.Throws<DomainException>(() => SavingsGoal.Create(Guid.Empty, "Goal", 100m, null, null, TestData.Now));
        Assert.Throws<DomainException>(() => SavingsGoal.Create(_userId, "Goal", 100m, null, new string('a', SavingsGoal.NotesMaxLength + 1), TestData.Now));
        Assert.Throws<DomainException>(() => SavingsGoal.Create(_userId, "Goal", 100m, DateOnly.MinValue, null, TestData.Now));
    }

    [Fact]
    public void Contributions_accumulate_exactly_and_completion_is_derived()
    {
        var goal = Create(100.05m);
        var requestId = Guid.NewGuid();
        var first = goal.AddContribution(requestId, 40.01m, TestData.Today, "  Deposit  ", TestData.Now);

        Assert.Equal(goal.Id, first.SavingsGoalId);
        Assert.Equal(_userId, first.UserId);
        Assert.Equal(requestId, first.RequestId);
        Assert.Equal(SavingsContributionKind.Contribution, first.Kind);
        Assert.Equal("Deposit", first.Notes);
        Assert.Equal(40.01m, first.SignedEffect);
        Assert.Null(first.ReversesContributionId);
        Assert.Equal(40.01m, goal.SavedAmount);
        Assert.Equal(60.04m, goal.RemainingAmount);
        Assert.Equal(SavingsGoalStatus.Active, goal.Status);

        goal.AddContribution(Guid.NewGuid(), 60.04m, TestData.Today, null, TestData.Now);
        Assert.Equal(100.05m, goal.SavedAmount);
        Assert.Equal(0m, goal.RemainingAmount);
        Assert.Equal(SavingsGoalStatus.Completed, goal.Status);

        goal.AddContribution(Guid.NewGuid(), 10.20m, TestData.Today, null, TestData.Now);
        Assert.Equal(110.25m, goal.SavedAmount);
        Assert.Equal(0m, goal.RemainingAmount);
        Assert.Equal(SavingsGoalStatus.Completed, goal.Status);
        Assert.Equal(3, goal.Revision); // root changes even with a fixed clock
        Assert.Equal(3, goal.Contributions.Count);
    }

    [Fact]
    public void Whole_reversal_is_a_positive_linked_event_that_preserves_the_original()
    {
        var goal = Create();
        var original = goal.AddContribution(Guid.NewGuid(), 1000m, TestData.Today.AddDays(-1), "Allocation", TestData.Now);
        Assert.Equal(SavingsGoalStatus.Completed, goal.Status);
        var reversal = goal.ReverseContribution(original.Id, Guid.NewGuid(), TestData.Today, "  Correction  ", TestData.Later);

        Assert.NotEqual(original.Id, reversal.Id);
        Assert.Equal(SavingsContributionKind.Reversal, reversal.Kind);
        Assert.Equal(original.Id, reversal.ReversesContributionId);
        Assert.Equal(1000m, reversal.Amount);
        Assert.Equal(-1000m, reversal.SignedEffect);
        Assert.Equal(goal.Id, reversal.SavingsGoalId);
        Assert.Equal(_userId, reversal.UserId);
        Assert.Equal("Correction", reversal.Notes);
        Assert.Equal(1000m, original.Amount);
        Assert.Equal(SavingsContributionKind.Contribution, original.Kind);
        Assert.Equal("Allocation", original.Notes);
        Assert.Equal(0m, goal.SavedAmount);
        Assert.Equal(1000m, goal.RemainingAmount);
        Assert.Equal(SavingsGoalStatus.Active, goal.Status);
        Assert.Equal(2, goal.Contributions.Count);
        Assert.Equal(TestData.Later, goal.UpdatedAtUtc);
    }

    [Fact]
    public void Duplicate_requests_double_reversals_and_reversing_a_reversal_are_refused()
    {
        var goal = Create();
        var id = Guid.NewGuid();
        var entry = goal.AddContribution(id, 20m, TestData.Today, null, TestData.Now);
        Assert.Throws<DomainException>(() => goal.AddContribution(id, 10m, TestData.Today, null, TestData.Now));
        Assert.Throws<DomainException>(() => goal.ReverseContribution(entry.Id, id, TestData.Today, null, TestData.Now));
        var reversal = goal.ReverseContribution(entry.Id, Guid.NewGuid(), TestData.Today, null, TestData.Now);
        Assert.Throws<DomainException>(() => goal.ReverseContribution(entry.Id, Guid.NewGuid(), TestData.Today, null, TestData.Later));
        Assert.Throws<DomainException>(() => goal.ReverseContribution(reversal.Id, Guid.NewGuid(), TestData.Today, null, TestData.Later));
        Assert.Equal(2, goal.Contributions.Count);
        Assert.Equal(2, goal.Revision);
        Assert.Equal(0m, goal.SavedAmount);
    }

    [Fact]
    public void Another_goals_contribution_cannot_be_reversed()
    {
        var other = SavingsGoal.Create(TestData.NewUserId(), "Other", 100m, null, null, TestData.Now);
        var contribution = other.AddContribution(Guid.NewGuid(), 10m, TestData.Today, null, TestData.Now);
        var goal = Create();
        Assert.Throws<DomainException>(() => goal.ReverseContribution(contribution.Id, Guid.NewGuid(), TestData.Today, null, TestData.Now));
        Assert.Empty(goal.Contributions);
        Assert.Equal(0m, goal.SavedAmount);
        Assert.Equal(10m, other.SavedAmount);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.01")]
    [InlineData("0.001")]
    [InlineData("10000000000000000")]
    public void Invalid_contribution_never_changes_the_aggregate(string amount)
    {
        var goal = Create();
        Assert.Throws<DomainException>(() => goal.AddContribution(Guid.NewGuid(), TestData.Amount(amount), TestData.Today, null, TestData.Later));
        Assert.Empty(goal.Contributions);
        Assert.Equal(0, goal.Revision);
        Assert.Equal(TestData.Now, goal.UpdatedAtUtc);
    }

    [Fact]
    public void Invalid_requests_dates_and_notes_do_not_change_progress()
    {
        var goal = Create();
        Assert.Throws<DomainException>(() => goal.AddContribution(Guid.Empty, 10m, TestData.Today, null, TestData.Now));
        Assert.Throws<DomainException>(() => goal.AddContribution(Guid.NewGuid(), 10m, DateOnly.MinValue, null, TestData.Now));
        Assert.Throws<DomainException>(() => goal.AddContribution(Guid.NewGuid(), 10m, TestData.Today.AddDays(2), null, TestData.Now));
        Assert.Throws<DomainException>(() => goal.AddContribution(Guid.NewGuid(), 10m, TestData.Today, new string('a', 501), TestData.Now));
        var entry = goal.AddContribution(Guid.NewGuid(), 10m, TestData.Today, null, TestData.Now);
        Assert.Throws<DomainException>(() => goal.ReverseContribution(entry.Id, Guid.NewGuid(), TestData.Today.AddDays(-1), null, TestData.Now));
        Assert.Throws<DomainException>(() => goal.ReverseContribution(entry.Id, Guid.NewGuid(), TestData.Today.AddDays(2), null, TestData.Now));
        Assert.Equal(10m, goal.SavedAmount);
        Assert.Single(goal.Contributions);
        Assert.Equal(1, goal.Revision);
    }

    [Fact]
    public void Saved_total_cannot_exceed_supported_money_range()
    {
        var goal = Create();
        goal.AddContribution(Guid.NewGuid(), MoneyRules.MaxAmount, TestData.Today, null, TestData.Now);
        Assert.Throws<DomainException>(() => goal.AddContribution(Guid.NewGuid(), 0.01m, TestData.Today, null, TestData.Later));
        Assert.Equal(MoneyRules.MaxAmount, goal.SavedAmount);
        Assert.Single(goal.Contributions);
    }

    [Fact]
    public void Changing_target_can_reopen_completed_goal_without_modifying_history()
    {
        var goal = Create(50m);
        var entry = goal.AddContribution(Guid.NewGuid(), 50m, TestData.Today, null, TestData.Now);
        goal.Update(" Trip ", 100m, null, "  New target ", TestData.Later);

        Assert.Equal("Trip", goal.Name);
        Assert.Equal("New target", goal.Notes);
        Assert.Null(goal.TargetDate);
        Assert.Equal(50m, goal.SavedAmount);
        Assert.Equal(50m, goal.RemainingAmount);
        Assert.Equal(SavingsGoalStatus.Active, goal.Status);
        Assert.Same(entry, Assert.Single(goal.Contributions));
        Assert.Throws<DomainException>(() => goal.Update("Bad edit", 0m, null, null, TestData.Later));
        Assert.Equal("Trip", goal.Name);
        Assert.Equal(2, goal.Revision);
    }

    [Fact]
    public void Archive_is_idempotent_and_preserves_read_only_history()
    {
        var goal = Create();
        var entry = goal.AddContribution(Guid.NewGuid(), 20m, TestData.Today, null, TestData.Now);
        goal.Archive(TestData.Later);
        goal.Archive(TestData.Later.AddHours(1));
        Assert.Equal(SavingsGoalStatus.Archived, goal.Status);
        Assert.Equal(20m, goal.SavedAmount);
        Assert.Same(entry, Assert.Single(goal.Contributions));
        Assert.Equal(2, goal.Revision);
        Assert.Equal(TestData.Later, goal.UpdatedAtUtc);
        Assert.Throws<DomainException>(() => goal.AddContribution(Guid.NewGuid(), 1m, TestData.Today, null, TestData.Later));
        Assert.Throws<DomainException>(() => goal.ReverseContribution(entry.Id, Guid.NewGuid(), TestData.Today, null, TestData.Later));
        Assert.Throws<DomainException>(() => goal.Update("Changed", 200m, null, null, TestData.Later));
    }
}
