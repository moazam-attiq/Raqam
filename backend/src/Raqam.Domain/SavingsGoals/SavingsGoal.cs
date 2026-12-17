using Raqam.Domain.Common;

namespace Raqam.Domain.SavingsGoals;

/// <summary>Virtual goal allocation; all progress is derived from its append-only history.</summary>
public class SavingsGoal
{
    public const int NameMaxLength = 100;
    public const int NotesMaxLength = 500;

    private readonly List<SavingsContribution> _contributions = [];
    private SavingsGoal() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public decimal TargetAmount { get; private set; }
    public DateOnly? TargetDate { get; private set; }
    public string? Notes { get; private set; }
    public bool IsArchived { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    /// <summary>Always advances for a mutation, ensuring a root write even with a fixed clock (D070).</summary>
    public long Revision { get; private set; }
    public uint Version { get; private set; }

    // Repository must load complete history when materializing this aggregate.
    public IReadOnlyCollection<SavingsContribution> Contributions => _contributions.AsReadOnly();
    public decimal SavedAmount => _contributions.Sum(entry => entry.SignedEffect);
    public decimal RemainingAmount => Math.Max(0m, TargetAmount - SavedAmount);
    public SavingsGoalStatus Status => IsArchived ? SavingsGoalStatus.Archived
        : SavedAmount >= TargetAmount ? SavingsGoalStatus.Completed : SavingsGoalStatus.Active;

    public static SavingsGoal Create(Guid userId, string? name, decimal targetAmount,
        DateOnly? targetDate, string? notes, DateTime utcNow)
    {
        var goal = new SavingsGoal
        {
            Id = Guid.NewGuid(),
            UserId = Guard.NotEmpty(userId, "Owner"),
            CreatedAtUtc = utcNow,
        };
        goal.ApplyDetails(name, targetAmount, targetDate, notes);
        goal.UpdatedAtUtc = utcNow;
        return goal;
    }

    public void Update(string? name, decimal targetAmount, DateOnly? targetDate, string? notes, DateTime utcNow)
    {
        EnsureActive();
        ApplyDetails(name, targetAmount, targetDate, notes);
        Touch(utcNow);
    }

    public void Archive(DateTime utcNow)
    {
        if (IsArchived)
            return;
        IsArchived = true;
        Touch(utcNow);
    }

    public SavingsContribution AddContribution(Guid requestId, decimal amount,
        DateOnly contributionDate, string? notes, DateTime utcNow)
    {
        EnsureActive();
        EnsureNewRequest(requestId);
        var validAmount = MoneyRules.EnsurePositiveAmount(amount);
        var validDate = Guard.PostedDate(contributionDate, utcNow, "Contribution date");
        var validNotes = Guard.OptionalText(notes, NotesMaxLength, "Notes");
        MoneyRules.EnsureValidBalance(SavedAmount + validAmount, "Saved amount");

        var contribution = SavingsContribution.Record(this, requestId, SavingsContributionKind.Contribution,
            validAmount, validDate, validNotes, null, utcNow);
        _contributions.Add(contribution);
        Touch(utcNow);
        return contribution;
    }

    /// <summary>Reverse a whole allocation once; the original entry is never modified.</summary>
    public SavingsContribution ReverseContribution(Guid contributionId, Guid requestId,
        DateOnly reversalDate, string? notes, DateTime utcNow)
    {
        EnsureActive();
        EnsureNewRequest(requestId);
        var original = _contributions.SingleOrDefault(entry =>
            entry.Id == contributionId && entry.Kind == SavingsContributionKind.Contribution)
            ?? throw new DomainException("Contribution was not found.");
        if (_contributions.Any(entry => entry.ReversesContributionId == original.Id))
            throw new DomainException("This contribution has already been reversed.");

        var validDate = Guard.PostedDate(reversalDate, utcNow, "Reversal date");
        if (validDate < original.ContributionDate)
            throw new DomainException("Reversal date cannot be before the contribution date.");
        var validNotes = Guard.OptionalText(notes, NotesMaxLength, "Notes");

        var reversal = SavingsContribution.Record(this, requestId, SavingsContributionKind.Reversal,
            original.Amount, validDate, validNotes, original.Id, utcNow);
        _contributions.Add(reversal);
        Touch(utcNow);
        return reversal;
    }

    private void ApplyDetails(string? name, decimal targetAmount, DateOnly? targetDate, string? notes)
    {
        var validName = Guard.RequiredText(name, NameMaxLength, "Goal name");
        var validAmount = MoneyRules.EnsurePositiveAmount(targetAmount, "Target amount");
        var validDate = Guard.OptionalDate(targetDate, "Target date");
        var validNotes = Guard.OptionalText(notes, NotesMaxLength, "Notes");
        Name = validName;
        TargetAmount = validAmount;
        TargetDate = validDate;
        Notes = validNotes;
    }

    private void EnsureActive()
    {
        if (IsArchived)
            throw new DomainException("An archived savings goal cannot be changed.");
    }

    private void EnsureNewRequest(Guid requestId)
    {
        Guard.NotEmpty(requestId, "Request ID");
        if (_contributions.Any(entry => entry.RequestId == requestId))
            throw new DomainException("This savings history request has already been recorded.");
    }

    private void Touch(DateTime utcNow)
    {
        Revision++;
        UpdatedAtUtc = utcNow;
    }
}
