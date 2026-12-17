namespace Raqam.Domain.SavingsGoals;

/// <summary>
/// Immutable virtual allocation history. A reversal is another positive-amount row
/// linked to the original allocation, never a real account movement (D068).
/// </summary>
public class SavingsContribution
{
    private SavingsContribution() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid SavingsGoalId { get; private set; }
    public Guid RequestId { get; private set; }
    public SavingsContributionKind Kind { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly ContributionDate { get; private set; }
    public string? Notes { get; private set; }
    public Guid? ReversesContributionId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public decimal SignedEffect => Kind == SavingsContributionKind.Contribution ? Amount : -Amount;

    internal static SavingsContribution Record(
        SavingsGoal goal, Guid requestId, SavingsContributionKind kind, decimal amount,
        DateOnly date, string? notes, Guid? reversesId, DateTime utcNow) => new()
        {
            Id = Guid.NewGuid(),
            UserId = goal.UserId,
            SavingsGoalId = goal.Id,
            RequestId = requestId,
            Kind = kind,
            Amount = amount,
            ContributionDate = date,
            Notes = notes,
            ReversesContributionId = reversesId,
            CreatedAtUtc = utcNow,
        };
}
