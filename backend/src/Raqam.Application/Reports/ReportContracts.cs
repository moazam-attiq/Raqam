using Raqam.Application.Transactions;
using Raqam.Domain.Transactions;

namespace Raqam.Application.Reports;

public enum ReportGrouping { Daily, Weekly, Monthly, Yearly }

/// <summary>Inclusive calendar dates; category includes its children and account matches either transfer side.</summary>
public sealed record ReportQuery(DateOnly From = default, DateOnly To = default, Guid? AccountId = null,
    Guid? CategoryId = null, ReportGrouping Grouping = ReportGrouping.Monthly)
{
    public const int MaxDays = 3660;
    public static readonly DateOnly MinDate = new(2000, 1, 1);
    public TransactionQuery ToTransactionQuery() => new(From, To, AccountId: AccountId, CategoryId: CategoryId);
}

public sealed record ReportAmounts(decimal Income, decimal Expense, decimal Transfers, decimal DebtLent,
    decimal DebtBorrowed, decimal RepaymentReceived, decimal RepaymentPaid, int IncomeExpenseCount, int LedgerEntryCount)
{
    public decimal Net => Income - Expense;
}
public sealed record ReportPeriod(DateOnly From, DateOnly To, ReportAmounts Totals);
public sealed record CashFlowReport(DateOnly From, DateOnly To, ReportGrouping Grouping, ReportAmounts Totals,
    IReadOnlyList<ReportPeriod> Periods);
public sealed record BreakdownRow(Guid Id, string Name, decimal Income, decimal Expense)
{
    public decimal Net => Income - Expense;
}
public sealed record BreakdownReport(DateOnly From, DateOnly To, IReadOnlyList<BreakdownRow> Rows)
{
    public decimal Income => Rows.Sum(row => row.Income);
    public decimal Expense => Rows.Sum(row => row.Expense);
}
public sealed record BudgetReportQuery(int Year, int Month, Guid? CategoryId = null);
public sealed record BudgetReportRow(Guid? CategoryId, string Category, decimal Budget, decimal Spent,
    decimal Remaining, decimal PercentUsed, string Status);

/// <summary>Small grouped ledger projections, never an unbounded materialization of transactions.</summary>
public sealed record DailyLedgerTotal(DateOnly Date, TransactionType Type, decimal Amount, int Count);
public enum BreakdownDimension { Category, Account }
public sealed record LedgerBreakdownTotal(Guid Id, TransactionType Type, decimal Amount);
