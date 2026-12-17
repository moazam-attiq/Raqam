using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Raqam.Application.Budgets;
using Raqam.Application.Accounts;
using Raqam.Application.Common;
using Raqam.Application.Dashboard;
using Raqam.Application.Debts;
using Raqam.Application.SavingsGoals;
using Raqam.Application.Transactions;
using Raqam.Domain.Categories;
using Raqam.Domain.Debts;
using Raqam.Domain.SavingsGoals;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Api.Tests;

public class SavingsAndDebtTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Goals = "/api/v1/savings-goals";
    private const string Debts = "/api/v1/debts";
    private TestApiClient _user = null!;
    private AccountResponse _cash = null!;
    private readonly DateOnly _today = PakistanCalendar.Today(TimeProvider.System);

    public async Task InitializeAsync()
    {
        _user = await TestApiClient.CreateAsync(factory, "m8");
        _cash = await _user.CreateAccountAsync("Cash", 1000m);
    }

    public async Task DisposeAsync() => await _user.DisposeAsync();

    private Task<SavingsGoalResponse> CreateGoalAsync() => _user.SendAsync<SavingsGoalResponse>(
        HttpMethod.Post, Goals, new CreateSavingsGoalRequest("Emergency", 300m, null, null), HttpStatusCode.Created);

    private CreateDebtRequest DebtRequest(DebtDirection direction = DebtDirection.Lent, decimal amount = 300m) =>
        new(Guid.NewGuid(), direction, "Friend", amount, _today.AddDays(-1), _cash.Id, _today, "Original");

    private Task<DebtResponse> CreateDebtAsync(CreateDebtRequest request) => _user.SendAsync<DebtResponse>(
        HttpMethod.Post, Debts, request, HttpStatusCode.Created);

    private AddDebtRepaymentRequest Repay(DebtResponse debt, decimal amount) =>
        new(Guid.NewGuid(), amount, _today, _cash.Id, null, debt.Version);

    private Task<DebtRepaymentResult> RepayAsync(DebtResponse debt, AddDebtRepaymentRequest request) =>
        _user.SendAsync<DebtRepaymentResult>(HttpMethod.Post, $"{Debts}/{debt.Id}/repayments", request, HttpStatusCode.OK);

    [Fact]
    public async Task Savings_history_is_virtual_idempotent_and_reversible()
    {
        var goal = await CreateGoalAsync();
        var path = $"{Goals}/{goal.Id}/contributions";
        var request = new AddSavingsContributionRequest(Guid.NewGuid(), 300m, _today, "Saved", goal.Version);
        var added = await _user.SendAsync<SavingsHistoryResult>(HttpMethod.Post, path, request, HttpStatusCode.OK);
        Assert.False(added.AlreadyRecorded);
        Assert.NotEqual(goal.Version, added.Goal.Version);
        Assert.Equal(SavingsGoalStatus.Completed, added.Goal.Status);
        Assert.Equal(300m, added.Goal.SavedAmount);
        var repeat = await _user.SendAsync<SavingsHistoryResult>(HttpMethod.Post, path, request, HttpStatusCode.OK);
        Assert.True(repeat.AlreadyRecorded);
        Assert.Equal(added.Contribution.Id, repeat.Contribution.Id);
        Assert.Equal(HttpStatusCode.Conflict, await _user.StatusAsync(HttpMethod.Post, path, request with { Amount = 100m }));
        var reversePath = $"{path}/{added.Contribution.Id}/reverse";
        var reverse = new ReverseSavingsContributionRequest(Guid.NewGuid(), _today, null, added.Goal.Version);
        var reversed = await _user.SendAsync<SavingsHistoryResult>(HttpMethod.Post, reversePath, reverse, HttpStatusCode.OK);
        Assert.Equal(0m, reversed.Goal.SavedAmount);
        Assert.Equal(SavingsGoalStatus.Active, reversed.Goal.Status);
        Assert.Equal(added.Contribution.Id, reversed.Contribution.ReversesContributionId);
        Assert.True((await _user.SendAsync<SavingsHistoryResult>(HttpMethod.Post, reversePath, reverse, HttpStatusCode.OK)).AlreadyRecorded);
        var history = await _user.GetAsync<List<SavingsContributionResponse>>(path);
        Assert.Equal(2, history.Count);
        Assert.True(history.Single(x => x.Id == added.Contribution.Id).IsReversed);
        Assert.Equal(1000m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
        Assert.Equal(0, (await _user.ListTransactionsAsync()).TotalCount);
        Assert.Equal(0m, (await _user.GetAsync<SavingsGoalResponse>($"{Goals}/{goal.Id}")).SavedAmount);
    }

    [Fact]
    public async Task Savings_archiving_preserves_history_and_blocks_new_writes()
    {
        var goal = await CreateGoalAsync();
        var url = $"{Goals}/{goal.Id}";
        var edited = await _user.SendAsync<SavingsGoalResponse>(HttpMethod.Put, url,
            new UpdateSavingsGoalRequest("Edited", 400m, null, null, goal.Version), HttpStatusCode.OK);
        Assert.Equal(HttpStatusCode.Conflict, await _user.StatusAsync(HttpMethod.Put, url,
            new UpdateSavingsGoalRequest("Stale", 400m, null, null, goal.Version)));
        var archived = await _user.SendAsync<SavingsGoalResponse>(HttpMethod.Post, $"{url}/archive",
            new ArchiveSavingsGoalRequest(edited.Version), HttpStatusCode.OK);
        Assert.Equal(SavingsGoalStatus.Archived, archived.Status);
        Assert.Empty(await _user.GetAsync<List<SavingsGoalResponse>>(Goals));
        Assert.Equal(goal.Id, Assert.Single(await _user.GetAsync<List<SavingsGoalResponse>>($"{Goals}?includeArchived=true")).Id);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{url}/contributions",
            new AddSavingsContributionRequest(Guid.NewGuid(), 1m, _today, null, archived.Version)));
    }

    [Theory]
    [InlineData(DebtDirection.Lent, TransactionType.DebtLent, TransactionType.DebtRepaymentReceived, 700, 800, 100, 300)]
    [InlineData(DebtDirection.Borrowed, TransactionType.DebtBorrowed, TransactionType.DebtRepaymentPaid, 1300, 1200, 300, 100)]
    public async Task Debt_movements_affect_balances_but_not_income_expense_or_import_matching(
        DebtDirection direction, TransactionType principalType, TransactionType repaymentType, int principalBalance,
        int finalBalance, int debtIn, int debtOut)
    {
        var request = DebtRequest(direction);
        var debt = await CreateDebtAsync(request);
        Assert.True(debt.IsDueToday);
        Assert.Equal((decimal)principalBalance, (await _user.GetBalanceAsync(_cash.Id)).Balance);
        var repayment = Repay(debt, 100m);
        var posted = await RepayAsync(debt, repayment);
        Assert.Equal(200m, posted.Debt.OutstandingAmount);
        Assert.NotEqual(debt.Version, posted.Debt.Version);
        var repeat = await RepayAsync(debt, repayment);
        Assert.True(repeat.AlreadyRecorded);
        Assert.Equal(posted.Repayment.Id, repeat.Repayment.Id);
        Assert.Equal(HttpStatusCode.Conflict, await _user.StatusAsync(HttpMethod.Post, $"{Debts}/{debt.Id}/repayments",
            repayment with { Amount = 50m }));
        var balance = await _user.GetBalanceAsync(_cash.Id);
        Assert.Equal((decimal)finalBalance, balance.Balance);
        Assert.Equal((decimal)debtIn, balance.DebtIn);
        Assert.Equal((decimal)debtOut, balance.DebtOut);
        Assert.Equal((decimal)principalBalance, (await _user.GetBalanceAsync(_cash.Id, _today.AddDays(-1))).Balance);
        var entries = (await _user.ListTransactionsAsync()).Items;
        Assert.Equal(2, entries.Count);
        Assert.All(entries, e => { Assert.Equal(debt.Id, e.DebtId); Assert.Null(e.CategoryId); });
        Assert.Null(entries.Single(e => e.Type == principalType).DebtRepaymentId);
        Assert.Equal(posted.Repayment.Id, entries.Single(e => e.Type == repaymentType).DebtRepaymentId);
        Assert.Equal(posted.Repayment.Id, Assert.Single(await _user.GetAsync<List<DebtRepaymentResponse>>($"{Debts}/{debt.Id}/repayments")).Id);
        var summary = await _user.GetAsync<DashboardSummaryResponse>(
            $"/api/v1/dashboard/summary?from={_today.AddDays(-1):yyyy-MM-dd}&to={_today:yyyy-MM-dd}");
        Assert.Equal(0m, summary.Current.Income);
        Assert.Equal(0m, summary.Current.Expense);
        Assert.Equal(0, summary.Current.TransactionCount);
        using var scope = factory.Services.CreateScope();
        var candidates = await scope.ServiceProvider.GetRequiredService<ITransactionRepository>()
            .GetEntriesForDuplicateCheckAsync(_user.UserId, _cash.Id, _today.AddDays(-1), _today, CancellationToken.None);
        Assert.Empty(candidates);
    }

    [Fact]
    public async Task Budget_and_monthly_reports_count_only_ordinary_income_and_expenses()
    {
        var food = await _user.CreateCategoryAsync("Food", CategoryType.Expense);
        var salary = await _user.CreateCategoryAsync("Salary", CategoryType.Income);
        var date = _today;
        var budget = await _user.SendAsync<BudgetResponse>(HttpMethod.Post, "/api/v1/budgets",
            new CreateBudgetRequest(date.Year, date.Month, 500m, null), HttpStatusCode.Created);
        await _user.CreateTransactionAsync(TransactionType.Income, 80m, date, _cash.Id, categoryId: salary.Id);
        await _user.CreateTransactionAsync(TransactionType.Expense, 40m, date, _cash.Id, categoryId: food.Id);
        var debt = await CreateDebtAsync(DebtRequest() with { TransactionDate = date });
        await RepayAsync(debt, Repay(debt, 100m));
        var current = await _user.GetAsync<BudgetResponse>($"/api/v1/budgets/{budget.Id}");
        Assert.Equal(40m, current.Spent);
        var monthly = Assert.Single(await _user.GetAsync<List<MonthlyTotalsResponse>>(
            $"/api/v1/dashboard/monthly?months=1&to={date:yyyy-MM-dd}"));
        Assert.Equal(80m, monthly.Income);
        Assert.Equal(40m, monthly.Expense);
        var summary = await _user.GetAsync<DashboardSummaryResponse>($"/api/v1/dashboard/summary?from={date:yyyy-MM-dd}&to={date:yyyy-MM-dd}");
        Assert.Equal(2, summary.Current.TransactionCount);
        Assert.Equal(40m, Assert.Single(summary.ExpenseByCategory).Amount);
        Assert.Equal(840m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
    }

    [Fact]
    public async Task Database_rejects_duplicate_principal_and_repayment_ledger_links()
    {
        var debt = await CreateDebtAsync(DebtRequest());
        await RepayAsync(debt, Repay(debt, 100m));
        foreach (var entry in (await _user.ListTransactionsAsync()).Items)
        {
            var state = await TestDatabase.SqlStateAsync(() => TestDatabase.WithDbAsync(factory, db =>
                db.Database.ExecuteSqlInterpolatedAsync($"""
                    INSERT INTO "Transactions" ("Id", "UserId", "Type", "Amount", "TransactionDate",
                        "SourceAccountId", "Description", "CreatedAtUtc", "UpdatedAtUtc", "DebtId", "DebtRepaymentId")
                    SELECT {Guid.NewGuid()}, "UserId", "Type", "Amount", "TransactionDate", "SourceAccountId",
                        "Description", "CreatedAtUtc", "UpdatedAtUtc", "DebtId", "DebtRepaymentId"
                    FROM "Transactions" WHERE "Id" = {entry.Id}
                    """)));
            Assert.Equal("23505", state);
        }
        Assert.Equal(2, (await _user.ListTransactionsAsync()).TotalCount);
    }

    [Fact]
    public async Task Debt_creation_retry_after_edit_does_not_post_again_and_ledger_is_protected()
    {
        var request = DebtRequest();
        var debt = await CreateDebtAsync(request);
        var edited = await _user.SendAsync<DebtResponse>(HttpMethod.Put, $"{Debts}/{debt.Id}",
            new UpdateDebtRequest("Edited", null, "New notes", debt.Version), HttpStatusCode.OK);
        Assert.NotEqual(debt.Version, edited.Version);
        var replay = await CreateDebtAsync(request);
        Assert.Equal(edited.Id, replay.Id);
        Assert.Equal(edited.PersonName, replay.PersonName);
        Assert.Equal(edited.Version, replay.Version);
        Assert.Equal(HttpStatusCode.Conflict, await _user.StatusAsync(HttpMethod.Post, Debts, request with { PersonName = "Different" }));
        var entry = Assert.Single((await _user.ListTransactionsAsync()).Items);
        var category = await _user.CreateCategoryAsync("Expense", CategoryType.Expense);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Put, $"/api/v1/transactions/{entry.Id}",
            new UpdateTransactionRequest(TransactionType.Expense, 300m, _today, _cash.Id, null, category.Id, null, null, entry.Version)));
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Delete, $"/api/v1/transactions/{entry.Id}?version={entry.Version}"));
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, "/api/v1/transactions",
            new CreateTransactionRequest(TransactionType.DebtLent, 100m, _today, _cash.Id, null, null, null, null)));
        Assert.Single((await _user.ListTransactionsAsync()).Items);
        Assert.Equal(700m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
    }

    [Fact]
    public async Task Insufficient_funds_and_overpayment_leave_no_partial_records()
    {
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, Debts, DebtRequest(amount: 1001m)));
        Assert.Empty(await _user.GetAsync<List<DebtResponse>>(Debts));
        Assert.Empty((await _user.ListTransactionsAsync()).Items);
        var debt = await CreateDebtAsync(DebtRequest(DebtDirection.Borrowed));
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{Debts}/{debt.Id}/repayments", Repay(debt, 301m)));
        var empty = await _user.CreateAccountAsync("Empty", 0m);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{Debts}/{debt.Id}/repayments",
            Repay(debt, 100m) with { AccountId = empty.Id }));
        Assert.Empty(await _user.GetAsync<List<DebtRepaymentResponse>>($"{Debts}/{debt.Id}/repayments"));
        Assert.Single((await _user.ListTransactionsAsync()).Items);
        var unchanged = await _user.GetAsync<DebtResponse>($"{Debts}/{debt.Id}");
        Assert.Equal(debt.Version, unchanged.Version);
        Assert.Equal(debt.OriginalAmount, unchanged.OutstandingAmount);
    }

    [Fact]
    public async Task Another_owner_cannot_read_or_mutate_goal_or_debt()
    {
        var goal = await CreateGoalAsync();
        var debt = await CreateDebtAsync(DebtRequest());
        await using var other = await TestApiClient.CreateAsync(factory, "m8other");
        Assert.Empty(await other.GetAsync<List<DebtResponse>>(Debts));
        Assert.Empty(await other.GetAsync<List<SavingsGoalResponse>>(Goals));
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Get, $"{Goals}/{goal.Id}/contributions"));
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Post, $"{Goals}/{goal.Id}/contributions",
            new AddSavingsContributionRequest(Guid.NewGuid(), 1m, _today, null, goal.Version)));
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Get, $"{Debts}/{debt.Id}/repayments"));
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Post, $"{Debts}/{debt.Id}/repayments", Repay(debt, 1m)));
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Post, Debts, DebtRequest()));
    }

    [Fact]
    public async Task Concurrent_repayments_cannot_exceed_outstanding_and_full_repayment_settles_debt()
    {
        var debt = await CreateDebtAsync(DebtRequest());
        var path = $"{Debts}/{debt.Id}/repayments";
        var outcomes = await Task.WhenAll(
            _user.StatusAsync(HttpMethod.Post, path, Repay(debt, 200m)),
            _user.StatusAsync(HttpMethod.Post, path, Repay(debt, 200m)));
        Assert.Single(outcomes, status => status == HttpStatusCode.OK);
        Assert.Single(outcomes, status => status == HttpStatusCode.Conflict);
        var remaining = await _user.GetAsync<DebtResponse>($"{Debts}/{debt.Id}");
        Assert.Equal(100m, remaining.OutstandingAmount);
        var settled = await RepayAsync(remaining, Repay(remaining, 100m));
        Assert.Equal(DebtStatus.Settled, settled.Debt.Status);
        Assert.Equal(0m, settled.Debt.OutstandingAmount);
        Assert.False(settled.Debt.IsDueToday);
        Assert.Equal(1000m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
        Assert.Equal(3, (await _user.ListTransactionsAsync()).TotalCount);
    }

    [Fact]
    public async Task Concurrent_savings_contributions_use_the_root_version()
    {
        var goal = await CreateGoalAsync();
        var path = $"{Goals}/{goal.Id}/contributions";
        var request = new AddSavingsContributionRequest(Guid.NewGuid(), 100m, _today, null, goal.Version);
        var outcomes = await Task.WhenAll(
            _user.StatusAsync(HttpMethod.Post, path, request),
            _user.StatusAsync(HttpMethod.Post, path, request with { RequestId = Guid.NewGuid() }));
        Assert.Single(outcomes, status => status == HttpStatusCode.OK);
        Assert.Single(outcomes, status => status == HttpStatusCode.Conflict);
        Assert.Single(await _user.GetAsync<List<SavingsContributionResponse>>(path));
        Assert.Equal(100m, (await _user.GetAsync<SavingsGoalResponse>($"{Goals}/{goal.Id}")).SavedAmount);
    }

    [Fact]
    public async Task Concurrent_outgoing_debts_cannot_overdraw_one_account()
    {
        var outcomes = await Task.WhenAll(
            _user.StatusAsync(HttpMethod.Post, Debts, DebtRequest(amount: 700m)),
            _user.StatusAsync(HttpMethod.Post, Debts, DebtRequest(amount: 700m)));
        Assert.Single(outcomes, status => status == HttpStatusCode.Created);
        Assert.Single(outcomes, status => status is HttpStatusCode.Conflict or HttpStatusCode.BadRequest);
        Assert.Single(await _user.GetAsync<List<DebtResponse>>(Debts));
        Assert.Single((await _user.ListTransactionsAsync()).Items);
        Assert.Equal(300m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
    }
}
