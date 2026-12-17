using Raqam.Domain.Debts;

namespace Raqam.Application.Debts;

public interface IDebtRepository
{
    Task<Debt?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken);
    Task<Debt?> FindByRequestAsync(Guid userId, Guid requestId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Debt>> ListAsync(Guid userId, CancellationToken cancellationToken);
    void Add(Debt debt);
    void AddRepayment(DebtRepayment repayment);
}
