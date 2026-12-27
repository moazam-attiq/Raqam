using System.Net;
using Raqam.Application.Accounts;
using Raqam.Application.Budgets;
using Raqam.Application.Categories;
using Raqam.Application.Debts;
using Raqam.Application.Reports;
using Raqam.Application.SavingsGoals;
using Raqam.Domain.Categories;
using Raqam.Domain.Debts;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Api.Tests;

public class ReportAndExportTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Range = "from=2026-01-01&to=2026-01-31";
    private static readonly DateOnly Day = new(2026, 1, 5);
    private TestApiClient _user = null!;
    private AccountResponse _cash = null!;
    private AccountResponse _bank = null!;
    private CategoryResponse _salary = null!;
    private CategoryResponse _food = null!;
    private CategoryResponse _child = null!;

    public async Task InitializeAsync()
    {
        _user = await TestApiClient.CreateAsync(factory, "m9");
        _cash = await _user.CreateAccountAsync("Cash", 5000m);
        _bank = await _user.CreateAccountAsync("Bank", 1000m);
        _salary = await _user.CreateCategoryAsync("Salary", CategoryType.Income);
        _food = await _user.CreateCategoryAsync("Food", CategoryType.Expense);
        _child = await _user.CreateCategoryAsync("Groceries", CategoryType.Expense, _food.Id);
    }
    public async Task DisposeAsync() => await _user.DisposeAsync();

    private async Task SeedAsync()
    {
        await _user.CreateTransactionAsync(TransactionType.Income, 1000m, Day, _cash.Id, categoryId: _salary.Id);
        await _user.CreateTransactionAsync(TransactionType.Expense, 200m, Day, _cash.Id, categoryId: _child.Id, description: "=1+1", merchant: "Test, shop");
        await _user.CreateTransactionAsync(TransactionType.Expense, 50m, Day, _bank.Id, categoryId: _food.Id);
        await _user.CreateTransactionAsync(TransactionType.Transfer, 100m, Day, _cash.Id, _bank.Id);
        await _user.CreateTransactionAsync(TransactionType.Expense, 10m, new DateOnly(2026, 2, 1), _cash.Id, categoryId: _child.Id);
        var debt = await _user.SendAsync<DebtResponse>(HttpMethod.Post, "/api/v1/debts",
            new CreateDebtRequest(Guid.NewGuid(), DebtDirection.Borrowed, "Friend", 300m, Day, _cash.Id, null, null), HttpStatusCode.Created);
        await _user.SendAsync<DebtRepaymentResult>(HttpMethod.Post, $"/api/v1/debts/{debt.Id}/repayments",
            new AddDebtRepaymentRequest(Guid.NewGuid(), 100m, Day, _bank.Id, null, debt.Version), HttpStatusCode.OK);
        var goal = await _user.SendAsync<SavingsGoalResponse>(HttpMethod.Post, "/api/v1/savings-goals",
            new CreateSavingsGoalRequest("Goal", 500m, null, null), HttpStatusCode.Created);
        await _user.SendAsync<SavingsHistoryResult>(HttpMethod.Post, $"/api/v1/savings-goals/{goal.Id}/contributions",
            new AddSavingsContributionRequest(Guid.NewGuid(), 50m, Day, null, goal.Version), HttpStatusCode.OK);
    }

    [Fact]
    public async Task Cash_flow_reconciles_and_keeps_non_ordinary_movements_separate()
    {
        await SeedAsync();
        var report = await _user.GetAsync<CashFlowReport>($"/api/v1/reports/cash-flow?{Range}&grouping=Daily");
        Assert.Equal(31, report.Periods.Count);
        Assert.Equal(1000m, report.Totals.Income);
        Assert.Equal(250m, report.Totals.Expense);
        Assert.Equal(750m, report.Totals.Net);
        Assert.Equal(100m, report.Totals.Transfers);
        Assert.Equal(300m, report.Totals.DebtBorrowed);
        Assert.Equal(100m, report.Totals.RepaymentPaid);
        Assert.Equal(3, report.Totals.IncomeExpenseCount);
        Assert.Equal(6, report.Totals.LedgerEntryCount);
        Assert.Equal(report.Totals.Net, report.Periods.Sum(p => p.Totals.Net));
        var monthly = await _user.GetAsync<CashFlowReport>($"/api/v1/reports/monthly-summary?{Range}");
        Assert.Equal(report.Totals, Assert.Single(monthly.Periods).Totals);
    }

    [Fact]
    public async Task Account_category_and_combined_filters_match_the_ledger()
    {
        await SeedAsync();
        var categories = await _user.GetAsync<BreakdownReport>($"/api/v1/reports/category-breakdown?{Range}");
        Assert.Equal(250m, categories.Rows.Single(r => r.Id == _food.Id).Expense);
        Assert.DoesNotContain(categories.Rows, r => r.Id == _child.Id);
        var accounts = await _user.GetAsync<BreakdownReport>($"/api/v1/reports/account-breakdown?{Range}");
        Assert.Equal(200m, accounts.Rows.Single(r => r.Id == _cash.Id).Expense);
        Assert.Equal(50m, accounts.Rows.Single(r => r.Id == _bank.Id).Expense);
        var filtered = await _user.GetAsync<CashFlowReport>($"/api/v1/reports/cash-flow?{Range}&accountId={_cash.Id}&categoryId={_food.Id}");
        Assert.Equal(200m, filtered.Totals.Expense);
        Assert.Equal(0m, filtered.Totals.Income);
        Assert.Equal(1, filtered.Totals.LedgerEntryCount);
        var bank = await _user.GetAsync<CashFlowReport>($"/api/v1/reports/cash-flow?{Range}&accountId={_bank.Id}");
        Assert.Equal(100m, bank.Totals.Transfers); // destination side is included once
    }

    [Fact]
    public async Task Budget_rows_reuse_existing_budget_math_without_summing_overlapping_plans()
    {
        await SeedAsync();
        await _user.SendAsync<BudgetResponse>(HttpMethod.Post, "/api/v1/budgets", new CreateBudgetRequest(2026, 1, 500m, null), HttpStatusCode.Created);
        await _user.SendAsync<BudgetResponse>(HttpMethod.Post, "/api/v1/budgets", new CreateBudgetRequest(2026, 1, 300m, _food.Id), HttpStatusCode.Created);
        var rows = await _user.GetAsync<List<BudgetReportRow>>("/api/v1/reports/budget-performance?year=2026&month=1");
        Assert.Equal(2, rows.Count);
        Assert.All(rows, r => Assert.Equal(250m, r.Spent));
        var filtered = await _user.GetAsync<List<BudgetReportRow>>($"/api/v1/reports/budget-performance?year=2026&month=1&categoryId={_food.Id}");
        Assert.Equal(50m, Assert.Single(filtered).Remaining);
    }

    [Fact]
    public async Task Csv_transaction_filters_names_formula_protection_and_signed_account_effect()
    {
        await SeedAsync();
        using var response = await _user.SendAsync(HttpMethod.Get, $"/api/v1/exports/transactions?format=csv&{Range}&accountId={_cash.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("raqam-account-history.csv", response.Content.Headers.ContentDisposition?.ToString());
        Assert.True(response.Headers.CacheControl?.NoStore);
        var csv = await response.Content.ReadAsStringAsync();
        Assert.Contains("Selected account change (PKR)", csv);
        Assert.Contains("\"'=1+1\"", csv);
        Assert.Contains("\"Food / Groceries\"", csv);
        Assert.Contains("\"Test, shop\"", csv);
        Assert.Contains("\"Transfer\",100.00,\"Cash\",\"Bank\"", csv);
        Assert.Contains(",-100.00", csv);
        Assert.Contains("\"Money borrowed\",300.00", csv);
        Assert.DoesNotContain("2026-02-01", csv);
        Assert.DoesNotContain(_cash.Id.ToString(), csv);
        Assert.DoesNotContain("Repayment paid", csv);
    }

    [Fact]
    public async Task Xlsx_downloads_use_same_owner_scoped_filters_and_typed_data()
    {
        await SeedAsync();
        using var transactions = await _user.SendAsync(HttpMethod.Get,
            $"/api/v1/exports/transactions?format=xlsx&{Range}&accountId={_cash.Id}");
        Assert.Equal(HttpStatusCode.OK, transactions.StatusCode);
        Assert.Equal(Raqam.Infrastructure.Exports.XlsxExportWriter.ContentType, transactions.Content.Headers.ContentType?.MediaType);
        Assert.Contains("raqam-account-history.xlsx", transactions.Content.Headers.ContentDisposition?.ToString());
        Assert.True(transactions.Headers.CacheControl?.NoStore);
        var sheet = XlsxExportTests.Sheet(await transactions.Content.ReadAsByteArrayAsync());
        Assert.Contains("Selected account change (PKR)", sheet.ToString());
        Assert.Contains("=1+1", sheet.ToString());
        Assert.DoesNotContain(_cash.Id.ToString(), sheet.ToString());
        Assert.Contains("-100.00", sheet.ToString());

        using var report = await _user.SendAsync(HttpMethod.Get, $"/api/v1/exports/report?type=cash-flow&format=xlsx&{Range}");
        Assert.Equal(HttpStatusCode.OK, report.StatusCode);
        Assert.Contains("raqam-cash-flow.xlsx", report.Content.Headers.ContentDisposition?.ToString());
        var reportSheet = XlsxExportTests.Sheet(await report.Content.ReadAsByteArrayAsync());
        Assert.Equal("1000.00", XlsxExportTests.Cell(reportSheet, "C2").Value);
        Assert.Equal("250.00", XlsxExportTests.Cell(reportSheet, "D2").Value);
        Assert.Equal("750.00", XlsxExportTests.Cell(reportSheet, "E2").Value);

        await using var other = await TestApiClient.CreateAsync(factory, "m9xlsxother");
        using var empty = await other.SendAsync(HttpMethod.Get, $"/api/v1/exports/transactions?format=xlsx&{Range}&accountId={_cash.Id}");
        Assert.Equal(HttpStatusCode.OK, empty.StatusCode);
        Assert.Single(XlsxExportTests.Sheet(await empty.Content.ReadAsByteArrayAsync())
            .Descendants(System.Xml.Linq.XName.Get("row", "http://schemas.openxmlformats.org/spreadsheetml/2006/main")));
    }

    [Fact]
    public async Task Pdf_downloads_use_the_same_authenticated_report_and_transaction_endpoints()
    {
        await SeedAsync();
        using var transactions = await _user.SendAsync(HttpMethod.Get,
            $"/api/v1/exports/transactions?format=pdf&{Range}&accountId={_cash.Id}");
        Assert.Equal(HttpStatusCode.OK, transactions.StatusCode);
        Assert.Equal("application/pdf", transactions.Content.Headers.ContentType?.MediaType);
        Assert.Contains("raqam-account-history.pdf", transactions.Content.Headers.ContentDisposition?.ToString());
        Assert.True(transactions.Headers.CacheControl?.NoStore);
        PdfExportTests.AssertPdf(await transactions.Content.ReadAsByteArrayAsync());

        using var report = await _user.SendAsync(HttpMethod.Get, $"/api/v1/exports/report?type=cash-flow&format=pdf&{Range}");
        Assert.Equal(HttpStatusCode.OK, report.StatusCode);
        Assert.Equal("application/pdf", report.Content.Headers.ContentType?.MediaType);
        Assert.Contains("raqam-cash-flow.pdf", report.Content.Headers.ContentDisposition?.ToString());
        PdfExportTests.AssertPdf(await report.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Reports_and_exports_do_not_expose_another_owners_data_and_validate_filters()
    {
        await SeedAsync();
        await using var other = await TestApiClient.CreateAsync(factory, "m9other");
        var empty = await other.GetAsync<CashFlowReport>($"/api/v1/reports/cash-flow?{Range}&accountId={_cash.Id}");
        Assert.Equal(0, empty.Totals.LedgerEntryCount);
        using var response = await other.SendAsync(HttpMethod.Get, $"/api/v1/exports/transactions?{Range}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("Groceries", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Get, "/api/v1/reports/cash-flow?from=2026-02-01&to=2026-01-01"));
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Get, "/api/v1/exports/report?type=unknown"));
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Get, "/api/v1/exports/transactions?format=zip"));
        using var report = await _user.SendAsync(HttpMethod.Get, $"/api/v1/exports/report?type=cash-flow&{Range}");
        Assert.Equal(HttpStatusCode.OK, report.StatusCode);
        Assert.Contains("1000.00,250.00,750.00,100.00", await report.Content.ReadAsStringAsync());
    }
}
