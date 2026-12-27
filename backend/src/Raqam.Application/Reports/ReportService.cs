using Raqam.Application.Accounts;
using Raqam.Application.Budgets;
using Raqam.Application.Categories;
using Raqam.Application.Common;
using Raqam.Application.Transactions;
using Raqam.Domain.Transactions;

namespace Raqam.Application.Reports;

public class ReportService(ITransactionRepository transactions, IAccountRepository accounts,
    ICategoryRepository categories, BudgetService budgets, ICurrentUser currentUser)
{
    public async Task<CashFlowReport> CashFlowAsync(ReportQuery query, CancellationToken ct)
    {
        var rows = await transactions.GetDailyLedgerTotalsAsync(currentUser.UserId, query.ToTransactionQuery(), ct);
        return ReportPeriods.Build(query, rows);
    }

    public async Task<BreakdownReport> CategoriesAsync(ReportQuery query, CancellationToken ct)
    {
        var rows = await transactions.GetLedgerBreakdownAsync(currentUser.UserId, query.ToTransactionQuery(), BreakdownDimension.Category, ct);
        var names = (await categories.ListAsync(currentUser.UserId, true, null, ct)).ToDictionary(c => c.Id);
        // Historical child spending rolls up under its parent exactly once, like the dashboard.
        var result = rows.GroupBy(r => names[r.Id].ParentCategoryId ?? r.Id)
            .Select(g => Breakdown(g.Key, names[g.Key].Name, g));
        return new BreakdownReport(query.From, query.To, Order(result));
    }

    public async Task<BreakdownReport> AccountsAsync(ReportQuery query, CancellationToken ct)
    {
        var rows = await transactions.GetLedgerBreakdownAsync(currentUser.UserId, query.ToTransactionQuery(), BreakdownDimension.Account, ct);
        var groups = rows.ToLookup(r => r.Id);
        var owned = await accounts.ListAsync(currentUser.UserId, true, ct);
        // Include zero-spending accounts, except when a particular account was selected.
        var result = owned.Where(a => query.AccountId is null || a.Id == query.AccountId)
            .Select(a => Breakdown(a.Id, a.Name, groups[a.Id]));
        return new BreakdownReport(query.From, query.To, Order(result));
    }

    public async Task<IReadOnlyList<BudgetReportRow>> BudgetPerformanceAsync(BudgetReportQuery query, CancellationToken ct)
    {
        var rows = await budgets.ListAsync(new BudgetQuery(query.Year, query.Month), ct);
        var owned = (await categories.ListAsync(currentUser.UserId, true, null, ct)).ToDictionary(c => c.Id, c => c.Name);
        // Overall and category budgets overlap; never add the displayed rows together.
        return rows.Where(r => query.CategoryId is null || r.CategoryId == query.CategoryId)
            .Select(r => new BudgetReportRow(r.CategoryId, r.CategoryId is { } id ? owned[id] : "Overall",
                r.Amount, r.Spent, r.Remaining, r.PercentUsed, r.Status.ToString())).ToList();
    }

    private static BreakdownRow Breakdown(Guid id, string name, IEnumerable<LedgerBreakdownTotal> rows) =>
        new(id, name, rows.Where(r => r.Type == TransactionType.Income).Sum(r => r.Amount),
            rows.Where(r => r.Type == TransactionType.Expense).Sum(r => r.Amount));

    private static IReadOnlyList<BreakdownRow> Order(IEnumerable<BreakdownRow> rows) =>
        rows.OrderByDescending(r => r.Expense).ThenByDescending(r => r.Income).ThenBy(r => r.Name, StringComparer.Ordinal).ThenBy(r => r.Id).ToList();
}

/// <summary>Calendar buckets are clipped to the requested inclusive dates, including empty periods.
/// Monday starts the week. Net describes ordinary income less expense, not virtual goal allocations or account cash movements.</summary>
public static class ReportPeriods
{
    public static CashFlowReport Build(ReportQuery query, IReadOnlyList<DailyLedgerTotal> rows)
    {
        var byPeriod = rows.ToLookup(r => Start(r.Date, query.Grouping));
        var periods = new List<ReportPeriod>();
        var start = query.From;
        while (true)
        {
            var key = Start(start, query.Grouping);
            var end = End(key, query.Grouping);
            if (end > query.To) end = query.To;
            periods.Add(new ReportPeriod(start, end, Amounts(byPeriod[key])));
            if (end == query.To) break;
            start = end.AddDays(1);
        }
        return new CashFlowReport(query.From, query.To, query.Grouping, Amounts(rows), periods);
    }

    private static DateOnly Start(DateOnly date, ReportGrouping grouping) => grouping switch
    {
        ReportGrouping.Weekly => date.AddDays(-((int)date.DayOfWeek + 6) % 7),
        ReportGrouping.Monthly => new(date.Year, date.Month, 1),
        ReportGrouping.Yearly => new(date.Year, 1, 1),
        _ => date,
    };

    private static DateOnly End(DateOnly start, ReportGrouping grouping) => grouping switch
    {
        ReportGrouping.Weekly => DateOnly.FromDayNumber(Math.Min(start.DayNumber + 6, DateOnly.MaxValue.DayNumber)),
        ReportGrouping.Monthly => new(start.Year, start.Month, DateTime.DaysInMonth(start.Year, start.Month)),
        ReportGrouping.Yearly => new(start.Year, 12, 31),
        _ => start,
    };

    private static ReportAmounts Amounts(IEnumerable<DailyLedgerTotal> rows)
    {
        var byType = rows.GroupBy(r => r.Type).ToDictionary(g => g.Key, g => (Amount: g.Sum(r => r.Amount), Count: g.Sum(r => r.Count)));
        decimal Amount(TransactionType type) => byType.GetValueOrDefault(type).Amount;
        return new(Amount(TransactionType.Income), Amount(TransactionType.Expense), Amount(TransactionType.Transfer),
            Amount(TransactionType.DebtLent), Amount(TransactionType.DebtBorrowed),
            Amount(TransactionType.DebtRepaymentReceived), Amount(TransactionType.DebtRepaymentPaid), byType.GetValueOrDefault(TransactionType.Income).Count + byType.GetValueOrDefault(TransactionType.Expense).Count,
            byType.Values.Sum(v => v.Count));
    }
}
