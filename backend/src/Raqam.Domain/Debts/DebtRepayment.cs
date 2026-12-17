namespace Raqam.Domain.Debts;

/// <summary>Immutable principal repayment; its sole account effect is the linked ledger row.</summary>
public class DebtRepayment
{
    private DebtRepayment() { }

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid DebtId { get; private set; }
    public Guid RequestId { get; private set; }
    public decimal Amount { get; private set; }
    public DateOnly RepaymentDate { get; private set; }
    public Guid AccountId { get; private set; }
    public string? Notes { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    internal static DebtRepayment Record(Debt debt, Guid requestId, decimal amount,
        DateOnly date, Guid accountId, string? notes, DateTime utcNow) => new()
    {
        Id = Guid.NewGuid(),
        UserId = debt.UserId,
        DebtId = debt.Id,
        RequestId = requestId,
        Amount = amount,
        RepaymentDate = date,
        AccountId = accountId,
        Notes = notes,
        CreatedAtUtc = utcNow,
    };
}
