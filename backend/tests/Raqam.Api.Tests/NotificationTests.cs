using System.Net;
using Raqam.Application.Accounts;
using Raqam.Application.Budgets;
using Raqam.Application.Categories;
using Raqam.Application.Common;
using Raqam.Application.Debts;
using Raqam.Application.Notifications;
using Raqam.Application.RecurringTransactions;
using Raqam.Application.SavingsGoals;
using Raqam.Domain.Categories;
using Raqam.Domain.Debts;
using Raqam.Domain.Notifications;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Api.Tests;

public sealed class NotificationTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Root = "/api/v1/notifications";
    private const string Preferences = "/api/v1/notification-preferences";
    private TestApiClient _user = null!;
    private AccountResponse _cash = null!;
    private CategoryResponse _food = null!;
    private readonly DateOnly _today = PakistanCalendar.Today(TimeProvider.System);

    public async Task InitializeAsync()
    {
        _user = await TestApiClient.CreateAsync(factory, "m9notifications");
        _cash = await _user.CreateAccountAsync("Cash", 1000m);
        _food = await _user.CreateCategoryAsync("Food", CategoryType.Expense);
    }

    public async Task DisposeAsync() => await _user.DisposeAsync();

    private Task<NotificationRefreshResult> Refresh() =>
        _user.SendAsync<NotificationRefreshResult>(HttpMethod.Post, Root + "/refresh", null, HttpStatusCode.OK);

    private Task<NotificationPage> List(string query = "") => _user.GetAsync<NotificationPage>(Root + query);

    private async Task<BudgetResponse> Budget(decimal spent)
    {
        var budget = await _user.SendAsync<BudgetResponse>(HttpMethod.Post, "/api/v1/budgets",
            new CreateBudgetRequest(_today.Year, _today.Month, 100m, _food.Id), HttpStatusCode.Created);
        await _user.CreateTransactionAsync(TransactionType.Expense, spent, _today, _cash.Id, categoryId: _food.Id);
        return budget;
    }

    [Fact]
    public async Task Read_only_inbox_and_explicit_refresh_deduplicate_even_when_marked_read()
    {
        var budget = await Budget(85m);
        Assert.Empty((await List()).Items); // GET never creates alerts.
        Assert.Equal(1, (await Refresh()).CreatedCount);
        var item = Assert.Single((await List()).Items);
        Assert.Equal(NotificationType.BudgetWarning, item.Type);
        Assert.Equal(budget.Id, item.RelatedEntityId);
        Assert.Equal(1, (await List()).UnreadCount);

        var read = await _user.SendAsync<NotificationReadResult>(HttpMethod.Post, $"{Root}/{item.Id}/read", null, HttpStatusCode.OK);
        Assert.Equal(0, read.UnreadCount);
        var timestamp = Assert.Single((await List()).Items).ReadAtUtc;
        Assert.NotNull(timestamp);
        await _user.SendAsync<NotificationReadResult>(HttpMethod.Post, $"{Root}/{item.Id}/read", null, HttpStatusCode.OK);
        Assert.Equal(timestamp, Assert.Single((await List()).Items).ReadAtUtc);
        Assert.Equal(0, (await Refresh()).CreatedCount);
        Assert.Empty((await List("?unreadOnly=true")).Items);

        await _user.CreateTransactionAsync(TransactionType.Expense, 15m, _today, _cash.Id, categoryId: _food.Id);
        Assert.Equal(1, (await Refresh()).CreatedCount);
        Assert.Equal(NotificationType.BudgetLimit, Assert.Single((await List("?unreadOnly=true")).Items).Type);
        Assert.Equal(2, (await List("?page=1&pageSize=1")).TotalCount);
        var allRead = await _user.SendAsync<NotificationReadResult>(HttpMethod.Post, Root + "/read-all", null, HttpStatusCode.OK);
        Assert.Equal(0, allRead.UnreadCount);
        Assert.All((await List()).Items, n => Assert.True(n.IsRead));
    }

    [Fact]
    public async Task Concurrent_refreshes_create_a_single_row_per_event()
    {
        await Budget(100m);
        var results = await Task.WhenAll(Refresh(), Refresh(), Refresh());
        Assert.Equal(2, results.Sum(r => r.CreatedCount));
        var inbox = await List();
        Assert.Equal(2, inbox.TotalCount);
        Assert.Equal(2, inbox.Items.Select(n => n.Type).Distinct().Count());
    }

    [Fact]
    public async Task Preferences_defaults_update_validation_and_future_generation()
    {
        Assert.Equal(NotificationSettings.Default, await _user.GetAsync<NotificationSettings>(Preferences));
        await Budget(75m);
        Assert.Equal(0, (await Refresh()).CreatedCount);
        var updated = NotificationSettings.Default with { BudgetWarningPercent = 70, BudgetLimitEnabled = false };
        Assert.Equal(updated, await _user.SendAsync<NotificationSettings>(HttpMethod.Put, Preferences, updated, HttpStatusCode.OK));
        Assert.Equal(updated, await _user.GetAsync<NotificationSettings>(Preferences));
        Assert.Equal(1, (await Refresh()).CreatedCount);
        Assert.Equal(0, (await Refresh()).CreatedCount);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Put, Preferences, updated with { BudgetWarningPercent = 100 }));
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Put, Preferences, new { budgetWarningEnabled = true }));
        await _user.SendAsync<NotificationSettings>(HttpMethod.Put, Preferences, updated with { BudgetWarningEnabled = false }, HttpStatusCode.OK);
        Assert.Equal(0, (await Refresh()).CreatedCount);
        Assert.Single((await List()).Items); // preferences affect future alerts, not history
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Get, Root + "?pageSize=101"));
    }

    [Fact]
    public async Task Recurring_debt_and_savings_notifications_reuse_current_financial_state()
    {
        var schedule = await _user.SendAsync<RecurringTransactionResponse>(HttpMethod.Post, "/api/v1/recurring-transactions",
            new CreateRecurringTransactionRequest("Rent", TransactionType.Expense, 100m, _cash.Id, _food.Id,
                RecurrenceFrequency.Monthly, _today.AddDays(2), null), HttpStatusCode.Created);
        var due = await _user.SendAsync<DebtResponse>(HttpMethod.Post, "/api/v1/debts",
            new CreateDebtRequest(Guid.NewGuid(), DebtDirection.Borrowed, "Due friend", 80m, _today.AddDays(-1), _cash.Id, _today, null), HttpStatusCode.Created);
        var overdue = await _user.SendAsync<DebtResponse>(HttpMethod.Post, "/api/v1/debts",
            new CreateDebtRequest(Guid.NewGuid(), DebtDirection.Borrowed, "Overdue friend", 80m, _today.AddDays(-2), _cash.Id, _today.AddDays(-1), null), HttpStatusCode.Created);
        var goal = await _user.SendAsync<SavingsGoalResponse>(HttpMethod.Post, "/api/v1/savings-goals",
            new CreateSavingsGoalRequest("Emergency", 100m, null, null), HttpStatusCode.Created);
        await _user.SendAsync<SavingsHistoryResult>(HttpMethod.Post, $"/api/v1/savings-goals/{goal.Id}/contributions",
            new AddSavingsContributionRequest(Guid.NewGuid(), 100m, _today, null, goal.Version), HttpStatusCode.OK);
        Assert.Equal(5, (await Refresh()).CreatedCount);
        var items = (await List()).Items;
        Assert.Contains(items, n => n.Type == NotificationType.RecurringUpcoming && n.RelatedEntityId == schedule.Id);
        Assert.Contains(items, n => n.Type == NotificationType.DebtDue && n.RelatedEntityId == due.Id);
        Assert.Contains(items, n => n.Type == NotificationType.DebtOverdue && n.RelatedEntityId == overdue.Id);
        Assert.Equal(2, items.Count(n => n.Type == NotificationType.SavingsMilestone && n.RelatedEntityId == goal.Id));
        Assert.Equal(0, (await Refresh()).CreatedCount);
    }

    [Fact]
    public async Task Notifications_reads_and_preferences_are_owner_scoped()
    {
        await Budget(85m);
        await Refresh();
        var notification = Assert.Single((await List()).Items);
        await using var other = await TestApiClient.CreateAsync(factory, "m9notificationother");
        Assert.Empty((await other.GetAsync<NotificationPage>(Root)).Items);
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Post, $"{Root}/{notification.Id}/read"));
        await other.SendAsync<NotificationReadResult>(HttpMethod.Post, Root + "/read-all", null, HttpStatusCode.OK);
        Assert.Equal(1, (await List()).UnreadCount);
        await other.SendAsync<NotificationSettings>(HttpMethod.Put, Preferences,
            NotificationSettings.Default with { BudgetWarningEnabled = false }, HttpStatusCode.OK);
        Assert.Equal(NotificationSettings.Default, await _user.GetAsync<NotificationSettings>(Preferences));
        Assert.Equal(0, (await other.SendAsync<NotificationRefreshResult>(HttpMethod.Post, Root + "/refresh", null, HttpStatusCode.OK)).CreatedCount);
    }
}
