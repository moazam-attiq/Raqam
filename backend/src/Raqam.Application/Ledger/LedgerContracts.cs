namespace Raqam.Application.Ledger;

/// <summary>
/// An account's balance and how it is made up (spec §6.4, D006):
/// <c>Balance = OpeningBalance + Income − Expense + TransfersIn − TransfersOut + DebtIn − DebtOut</c>.
/// </summary>
/// <param name="AsOf">The date the balance was taken up to and including; null means "now" (everything).</param>
public sealed record AccountBalanceResponse(
    Guid AccountId,
    string CurrencyCode,
    DateOnly? AsOf,
    decimal OpeningBalance,
    decimal Income,
    decimal Expense,
    decimal TransfersIn,
    decimal TransfersOut,
    decimal Balance,
    decimal DebtIn = 0m,
    decimal DebtOut = 0m);

/// <summary>Income and expense for a date range. Transfers and debt movements are never counted (business rule 3).</summary>
public sealed record LedgerTotalsResponse(
    DateOnly? From,
    DateOnly? To,
    Guid? AccountId,
    decimal Income,
    decimal Expense,
    decimal Net,
    int TransactionCount);
