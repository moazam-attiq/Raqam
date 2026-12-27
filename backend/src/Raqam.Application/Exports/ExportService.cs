using Raqam.Application.Accounts;
using Raqam.Application.Categories;
using Raqam.Application.Common;
using Raqam.Application.Reports;
using Raqam.Application.Transactions;
using Raqam.Domain.Common;
using Raqam.Domain.Transactions;

namespace Raqam.Application.Exports;

public class ExportService(ITransactionRepository transactions, IAccountRepository accounts,
    ICategoryRepository categories, ReportService reports, ICurrentUser currentUser)
{
    public async Task<ExportTable> TransactionsAsync(TransactionExportQuery query, CancellationToken ct)
    {
        var owner = currentUser.UserId;
        // One bounded query, not pages that might shift during concurrent writes.
        var list = await transactions.GetExportRowsAsync(owner, query.Filter(), TransactionExportQuery.MaxRows + 1, ct);
        if (list.Count > TransactionExportQuery.MaxRows)
            throw new DomainException($"Export contains more than {TransactionExportQuery.MaxRows} rows. Narrow the filters and try again.");
        var accountNames = (await accounts.ListAsync(owner, true, ct)).ToDictionary(a => a.Id, a => a.Name);
        var categoryRows = (await categories.ListAsync(owner, true, null, ct)).ToDictionary(c => c.Id);
        string CategoryName(Guid? id)
        {
            if (id is not { } key || !categoryRows.TryGetValue(key, out var c)) return "";
            return c.ParentCategoryId is { } parent && categoryRows.TryGetValue(parent, out var p) ? $"{p.Name} / {c.Name}" : c.Name;
        }
        var headings = new List<string> { "Date", "Type", "Amount (PKR)", "Source account", "Destination account", "Category", "Description", "Merchant" };
        if (query.AccountId.HasValue) headings.Add("Selected account change (PKR)");
        var rows = list.Select(t =>
        {
            var cells = new List<object?> { t.TransactionDate, TypeLabel(t.Type), t.Amount, accountNames.GetValueOrDefault(t.SourceAccountId, ""),
                t.DestinationAccountId is { } destination ? accountNames.GetValueOrDefault(destination, "") : "",
                CategoryName(t.CategoryId), t.Description, t.Merchant };
            if (query.AccountId is { } selected) cells.Add(t.SignedEffectOn(selected));
            return cells.ToArray();
        }).ToList();
        return new ExportTable(query.AccountId.HasValue ? "raqam-account-history" : "raqam-transactions", headings, rows);
    }

    public async Task<ExportTable> ReportAsync(ReportExportQuery query, CancellationToken ct)
    {
        if (query.IsBudget)
        {
            var rows = await reports.BudgetPerformanceAsync(query.BudgetFilter(), ct);
            return new ExportTable("raqam-budget-performance",
                ["Year", "Month", "Category", "Budget (PKR)", "Spent (PKR)", "Remaining (PKR)", "Used (%)", "Status"],
                rows.Select(r => new object?[] { query.Year, query.Month, r.Category, r.Budget, r.Spent, r.Remaining, r.PercentUsed, r.Status }).ToList());
        }
        if (query.Type is "category-breakdown" or "account-breakdown")
        {
            var data = query.Type == "category-breakdown" ? await reports.CategoriesAsync(query.Filter(), ct) : await reports.AccountsAsync(query.Filter(), ct);
            return new ExportTable($"raqam-{query.Type}",
                ["From", "To", query.Type == "category-breakdown" ? "Category" : "Account", "Income (PKR)", "Expense (PKR)", "Net (PKR)"],
                data.Rows.Select(r => new object?[] { data.From, data.To, r.Name, r.Income, r.Expense, r.Net }).ToList());
        }

        var filter = query.Filter();
        if (query.Type is "monthly-summary" or "savings-trend") filter = filter with { Grouping = ReportGrouping.Monthly };
        var flow = await reports.CashFlowAsync(filter, ct);
        return new ExportTable($"raqam-{query.Type}",
            ["From", "To", "Income (PKR)", "Expense (PKR)", "Net (PKR)", "Transfers (PKR)", "Money lent (PKR)", "Money borrowed (PKR)",
                "Repayments received (PKR)", "Repayments paid (PKR)", "Income/expense count", "Ledger entry count"],
            flow.Periods.Select(p => new object?[] { p.From, p.To, p.Totals.Income, p.Totals.Expense, p.Totals.Net,
                p.Totals.Transfers, p.Totals.DebtLent, p.Totals.DebtBorrowed, p.Totals.RepaymentReceived, p.Totals.RepaymentPaid,
                p.Totals.IncomeExpenseCount, p.Totals.LedgerEntryCount }).ToList());
    }

    private static string TypeLabel(TransactionType type) => type switch
    {
        TransactionType.DebtLent => "Money lent",
        TransactionType.DebtBorrowed => "Money borrowed",
        TransactionType.DebtRepaymentReceived => "Repayment received",
        TransactionType.DebtRepaymentPaid => "Repayment paid",
        _ => type.ToString(),
    };
}
