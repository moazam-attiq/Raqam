using Raqam.Application.Accounts;
using Raqam.Application.Common;
using Raqam.Application.Ledger;
using Raqam.Application.Transactions;
using Raqam.Domain.Accounts;
using Raqam.Domain.Debts;
using Raqam.Domain.Transactions;

namespace Raqam.Application.Debts;

/// <summary>Every debt cash change and its history record commit together (D069–D070).</summary>
public class DebtService(IDebtRepository debts, IAccountRepository accounts, ITransactionRepository transactions,
    BalanceGuard balanceGuard, IUnitOfWork unitOfWork, ICurrentUser currentUser, TimeProvider clock)
{
    public async Task<IReadOnlyList<DebtResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var today = PakistanCalendar.Today(clock);
        return (await debts.ListAsync(currentUser.UserId, cancellationToken))
            .OrderBy(debt => debt.Status == DebtStatus.Settled).ThenBy(debt => debt.DueDate is null).ThenBy(debt => debt.DueDate)
            .ThenByDescending(debt => debt.TransactionDate).ThenBy(debt => debt.Id)
            .Select(debt => debt.ToResponse(today)).ToList();
    }

    public async Task<DebtResponse> GetAsync(Guid id, CancellationToken cancellationToken) =>
        (await FindAsync(id, cancellationToken)).ToResponse(PakistanCalendar.Today(clock));

    public async Task<IReadOnlyList<DebtRepaymentResponse>> HistoryAsync(Guid id, CancellationToken cancellationToken) =>
        (await FindAsync(id, cancellationToken)).Repayments
            .OrderByDescending(repayment => repayment.RepaymentDate).ThenByDescending(repayment => repayment.CreatedAtUtc)
            .ThenBy(repayment => repayment.Id).Select(repayment => repayment.ToResponse()).ToList();

    public async Task<DebtResponse> CreateAsync(CreateDebtRequest request, CancellationToken cancellationToken)
    {
        var existing = await debts.FindByRequestAsync(currentUser.UserId, request.RequestId, cancellationToken);
        if (existing is not null)
        {
            if (!existing.MatchesCreation(request.Direction!.Value, request.PersonName, request.OriginalAmount,
                request.TransactionDate, request.AccountId, request.DueDate, request.Notes))
                throw new ConflictException("This request ID was already used with different debt data.");
            return existing.ToResponse(PakistanCalendar.Today(clock));
        }

        var account = await FindAccountAsync(request.AccountId, cancellationToken);
        var (debt, movement) = Debt.Create(currentUser.UserId, request.RequestId, request.Direction!.Value,
            request.PersonName, request.OriginalAmount, request.TransactionDate, account, request.DueDate, request.Notes, Now());
        await EnsureMovementAsync(account, movement, cancellationToken);
        debts.Add(debt);
        transactions.Add(movement);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return debt.ToResponse(PakistanCalendar.Today(clock));
    }

    public async Task<DebtResponse> UpdateAsync(Guid id, UpdateDebtRequest request, CancellationToken cancellationToken)
    {
        var debt = await FindAsync(id, cancellationToken);
        EnsureVersion(debt, request.Version);
        debt.UpdateDetails(request.PersonName, request.DueDate, request.Notes, Now());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return debt.ToResponse(PakistanCalendar.Today(clock));
    }

    public async Task<DebtRepaymentResult> AddRepaymentAsync(Guid id, AddDebtRepaymentRequest request,
        CancellationToken cancellationToken)
    {
        var debt = await FindAsync(id, cancellationToken);
        var existing = debt.Repayments.SingleOrDefault(repayment => repayment.RequestId == request.RequestId);
        if (existing is not null)
        {
            if (existing.Amount != request.Amount || existing.RepaymentDate != request.RepaymentDate
                || existing.AccountId != request.AccountId || existing.Notes != Normalize(request.Notes))
                throw new ConflictException("This request ID was already used with different repayment data.");
            return Result(debt, existing, true);
        }

        EnsureVersion(debt, request.Version);
        var account = await FindAccountAsync(request.AccountId, cancellationToken);
        var (repayment, movement) = debt.RecordRepayment(request.RequestId, request.Amount, request.RepaymentDate,
            account, request.Notes, Now());
        await EnsureMovementAsync(account, movement, cancellationToken);
        debts.AddRepayment(repayment);
        transactions.Add(movement);
        // Tracked aggregate revision and new child are saved with the linked ledger row.
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result(debt, repayment, false);
    }

    private async Task EnsureMovementAsync(Account account, Transaction movement, CancellationToken cancellationToken)
    {
        await balanceGuard.EnsureNotOverdrawnAsync([new BalanceChange(account, movement.SignedEffectOn(account.Id))], cancellationToken);
        // Both directions must still target an active account at commit. A concurrent archive
        // or other row update conflicts, even on a fixed clock; no unlinked debt can commit.
        account.Touch(Now());
        accounts.MarkForConcurrency(account);
    }

    private DebtRepaymentResult Result(Debt debt, DebtRepayment repayment, bool replay) =>
        new(debt.ToResponse(PakistanCalendar.Today(clock)), repayment.ToResponse(), replay);

    private async Task<Debt> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await debts.FindAsync(currentUser.UserId, id, cancellationToken) ?? throw new NotFoundException("Debt was not found.");

    private async Task<Account> FindAccountAsync(Guid id, CancellationToken cancellationToken) =>
        await accounts.FindAsync(currentUser.UserId, id, cancellationToken) ?? throw new NotFoundException("Account was not found.");

    private static void EnsureVersion(Debt debt, uint version)
    {
        if (debt.Version != version)
            throw new ConflictException("This debt changed. Reload it and try again.");
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private DateTime Now() => clock.GetUtcNow().UtcDateTime;
}
