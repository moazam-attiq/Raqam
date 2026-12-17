using Microsoft.EntityFrameworkCore;
using Raqam.Application.Debts;
using Raqam.Domain.Debts;

namespace Raqam.Infrastructure.Persistence.Repositories;

public class DebtRepository(RaqamDbContext db) : IDebtRepository
{
    public Task<Debt?> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        db.Debts.Include(debt => debt.Repayments)
            .FirstOrDefaultAsync(debt => debt.UserId == userId && debt.Id == id, cancellationToken);

    public Task<Debt?> FindByRequestAsync(Guid userId, Guid requestId, CancellationToken cancellationToken) =>
        db.Debts.Include(debt => debt.Repayments)
            .FirstOrDefaultAsync(debt => debt.UserId == userId && debt.RequestId == requestId, cancellationToken);

    public async Task<IReadOnlyList<Debt>> ListAsync(Guid userId, CancellationToken cancellationToken) =>
        await db.Debts.AsNoTracking().Where(debt => debt.UserId == userId).Include(debt => debt.Repayments)
            .ToListAsync(cancellationToken);

    public void Add(Debt debt) => db.Debts.Add(debt);
    public void AddRepayment(DebtRepayment repayment) => db.DebtRepayments.Add(repayment);
}
