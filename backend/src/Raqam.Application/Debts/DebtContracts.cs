using Raqam.Domain.Debts;

namespace Raqam.Application.Debts;

public sealed record CreateDebtRequest(Guid RequestId, DebtDirection? Direction, string? PersonName, decimal OriginalAmount,
    DateOnly TransactionDate, Guid AccountId, DateOnly? DueDate, string? Notes);
public sealed record UpdateDebtRequest(string? PersonName, DateOnly? DueDate, string? Notes, uint Version);
public sealed record AddDebtRepaymentRequest(Guid RequestId, decimal Amount, DateOnly RepaymentDate,
    Guid AccountId, string? Notes, uint Version);

public sealed record DebtResponse(Guid Id, DebtDirection Direction, string PersonName, decimal OriginalAmount, DateOnly TransactionDate,
    Guid AccountId, DateOnly? DueDate, string? Notes, DebtStatus Status, decimal RepaidAmount, decimal OutstandingAmount,
    bool IsDueToday, bool IsOverdue, DateTime CreatedAtUtc, DateTime UpdatedAtUtc, uint Version);
public sealed record DebtRepaymentResponse(Guid Id, Guid RequestId, decimal Amount, DateOnly RepaymentDate,
    Guid AccountId, string? Notes, DateTime CreatedAtUtc);
public sealed record DebtRepaymentResult(DebtResponse Debt, DebtRepaymentResponse Repayment, bool AlreadyRecorded);

internal static class DebtMappings
{
    public static DebtResponse ToResponse(this Debt debt, DateOnly today) =>
        new(debt.Id, debt.Direction, debt.PersonName, debt.OriginalAmount, debt.TransactionDate, debt.AccountId,
            debt.DueDate, debt.Notes, debt.Status, debt.RepaidAmount, debt.OutstandingAmount, debt.IsDueToday(today),
            debt.IsOverdue(today), debt.CreatedAtUtc, debt.UpdatedAtUtc, debt.Version);
    public static DebtRepaymentResponse ToResponse(this DebtRepayment repayment) =>
        new(repayment.Id, repayment.RequestId, repayment.Amount, repayment.RepaymentDate, repayment.AccountId,
            repayment.Notes, repayment.CreatedAtUtc);
}
