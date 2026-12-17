using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Raqam.Application.Accounts;
using Raqam.Application.Categories;
using Raqam.Application.RecurringTransactions;
using Raqam.Application.Transactions;
using Raqam.Domain.Categories;
using Raqam.Domain.RecurringTransactions;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Api.Tests;

/// <summary>
/// Real database/API tests for M7 persistence and generation. The automatic service is
/// invoked directly in an unauthenticated scope (like the background worker).
/// </summary>
public class RecurringTransactionTests(ApiFactory factory) : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Root = "/api/v1/recurring-transactions";
    private TestApiClient _user = null!;
    private AccountResponse _cash = null!;
    private CategoryResponse _food = null!;
    private CategoryResponse _salary = null!;
    private readonly DateOnly _today = RecurringClock.Today(TimeProvider.System);

    public async Task InitializeAsync()
    {
        _user = await TestApiClient.CreateAsync(factory, "recurring");
        _cash = await _user.CreateAccountAsync("Recurring cash", 1000m);
        _food = await _user.CreateCategoryAsync("Recurring food", CategoryType.Expense);
        _salary = await _user.CreateCategoryAsync("Recurring salary", CategoryType.Income);
    }

    public async Task DisposeAsync() => await _user.DisposeAsync();

    private CreateRecurringTransactionRequest Request(DateOnly? start = null, decimal amount = 100m,
        TransactionType type = TransactionType.Expense, Guid? category = null, DateOnly? end = null) =>
        new("Test schedule", type, amount, _cash.Id, category ?? (type == TransactionType.Income ? _salary.Id : _food.Id),
            RecurrenceFrequency.Daily, start ?? _today, end);

    private Task<RecurringTransactionResponse> CreateAsync(CreateRecurringTransactionRequest? request = null) =>
        _user.SendAsync<RecurringTransactionResponse>(HttpMethod.Post, Root, request ?? Request(), HttpStatusCode.Created);

    private Task<RecurringTransactionResponse> GetAsync(Guid id) =>
        _user.GetAsync<RecurringTransactionResponse>($"{Root}/{id}");

    private Task<RecurringTransactionResponse> LifecycleAsync(RecurringTransactionResponse schedule, string command) =>
        _user.SendAsync<RecurringTransactionResponse>(HttpMethod.Post, $"{Root}/{schedule.Id}/{command}",
            new RecurringLifecycleRequest(schedule.Version), HttpStatusCode.OK);

    private Task<RecurringOccurrenceResult> ResolveAsync(RecurringTransactionResponse schedule, string command = "generate") =>
        _user.SendAsync<RecurringOccurrenceResult>(HttpMethod.Post, $"{Root}/{schedule.Id}/{command}",
            new ResolveRecurringOccurrenceRequest(schedule.NextOccurrenceDate!.Value, schedule.Version), HttpStatusCode.OK);

    private async Task<RecurringOccurrenceResult> RunAutomaticAsync(RecurringTransactionResponse schedule)
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<RecurringOccurrenceGenerator>()
            .GenerateAutomaticallyAsync(new RecurringCandidate(_user.UserId, schedule.Id, schedule.NextOccurrenceDate!.Value),
                CancellationToken.None);
    }

    [Fact]
    public async Task Creating_and_editing_a_template_does_not_post_money()
    {
        var schedule = await CreateAsync(Request(start: _today.AddDays(1)));
        Assert.Equal(RecurringStatus.Active, schedule.Status);
        Assert.False(schedule.DueToday);
        Assert.Equal(schedule.Id, (await GetAsync(schedule.Id)).Id);
        Assert.Equal(schedule.Id, Assert.Single(await _user.GetAsync<IReadOnlyList<RecurringTransactionResponse>>(Root)).Id);

        var update = new UpdateRecurringTransactionRequest("Edited template", TransactionType.Expense, 150m,
            _cash.Id, _food.Id, RecurrenceFrequency.Weekly, _today.AddDays(2), null, schedule.Version);
        var edited = await _user.SendAsync<RecurringTransactionResponse>(HttpMethod.Put, $"{Root}/{schedule.Id}", update, HttpStatusCode.OK);
        Assert.Equal("Edited template", edited.Name);
        Assert.Equal(150m, edited.Amount);
        Assert.Equal(_today.AddDays(2), edited.NextOccurrenceDate);
        Assert.NotEqual(schedule.Version, edited.Version);
        Assert.Equal(HttpStatusCode.Conflict, await _user.StatusAsync(HttpMethod.Put, $"{Root}/{schedule.Id}", update));
        Assert.Equal(0, (await _user.ListTransactionsAsync()).TotalCount);
        Assert.Equal(1000m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
    }

    [Fact]
    public async Task Automatic_generation_posts_todays_expense_once_and_works_without_http_user()
    {
        var schedule = await CreateAsync();
        Assert.True(schedule.DueToday);

        using (var scope = factory.Services.CreateScope())
        {
            var due = await scope.ServiceProvider.GetRequiredService<IRecurringTransactionRepository>()
                .ListDueTodayAsync(_today, CancellationToken.None);
            Assert.Contains(due, candidate => candidate.UserId == _user.UserId && candidate.ScheduleId == schedule.Id);
        }

        var result = await RunAutomaticAsync(schedule);
        Assert.Equal(OccurrenceResultStatus.Generated, result.Status);
        Assert.NotNull(result.TransactionId);
        Assert.Equal(_today, result.Schedule.LastGeneratedOccurrence);
        Assert.Equal(_today.AddDays(1), result.Schedule.NextOccurrenceDate);

        var entry = await _user.GetAsync<TransactionResponse>($"/api/v1/transactions/{result.TransactionId}");
        Assert.Equal(schedule.Id, entry.RecurringTransactionId);
        Assert.Equal(_today, entry.RecurringOccurrenceDate);
        Assert.Equal(_today, entry.TransactionDate);
        Assert.Equal(900m, (await _user.GetBalanceAsync(_cash.Id)).Balance);

        var repeated = await RunAutomaticAsync(schedule);
        Assert.Equal(OccurrenceResultStatus.AlreadyResolved, repeated.Status);
        Assert.Equal(1, (await _user.ListTransactionsAsync()).TotalCount);
    }

    [Fact]
    public async Task Missed_occurrences_require_explicit_oldest_first_review()
    {
        var schedule = await CreateAsync(Request(start: _today.AddDays(-2), type: TransactionType.Income));
        Assert.True(schedule.NeedsReview);

        var automatic = await RunAutomaticAsync(schedule);
        Assert.Equal(OccurrenceResultStatus.NotDue, automatic.Status);
        Assert.Equal(0, (await _user.ListTransactionsAsync()).TotalCount);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{Root}/{schedule.Id}/generate",
            new ResolveRecurringOccurrenceRequest(_today, schedule.Version)));

        var posted = await ResolveAsync(schedule);
        Assert.Equal(OccurrenceResultStatus.Generated, posted.Status);
        Assert.Equal(_today.AddDays(-2), posted.Schedule.LastGeneratedOccurrence);
        var skipped = await ResolveAsync(posted.Schedule, "skip");
        Assert.Equal(OccurrenceResultStatus.Skipped, skipped.Status);
        Assert.Equal(_today.AddDays(-1), skipped.Schedule.LastResolvedOccurrence);
        Assert.True(skipped.Schedule.DueToday);

        Assert.Equal(1, (await _user.ListTransactionsAsync()).TotalCount);
        Assert.Equal(1100m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
    }

    [Fact]
    public async Task Retry_after_manual_transaction_deletion_does_not_recreate_occurrence()
    {
        var schedule = await CreateAsync();
        var result = await ResolveAsync(schedule);
        Assert.Equal(OccurrenceResultStatus.Generated, result.Status);
        Assert.Equal(HttpStatusCode.NoContent, await _user.StatusAsync(HttpMethod.Delete,
            $"/api/v1/transactions/{result.TransactionId}"));

        var retry = await ResolveAsync(schedule);
        Assert.Equal(OccurrenceResultStatus.AlreadyResolved, retry.Status);
        Assert.Null(retry.TransactionId);
        Assert.Equal(0, (await _user.ListTransactionsAsync()).TotalCount);
        Assert.Equal(_today, (await GetAsync(schedule.Id)).LastResolvedOccurrence);
        Assert.Equal(1000m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
    }

    [Fact]
    public async Task A_blocked_occurrence_does_not_advance_and_can_be_retried_after_funding()
    {
        var schedule = await CreateAsync(Request(amount: 1100m));
        Assert.Equal(RecurringBlockReason.InsufficientBalance, (await GetAsync(schedule.Id)).BlockedReason);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{Root}/{schedule.Id}/generate",
            new ResolveRecurringOccurrenceRequest(_today, schedule.Version)));
        var afterFailure = await GetAsync(schedule.Id);
        Assert.Equal(_today, afterFailure.NextOccurrenceDate);
        Assert.Null(afterFailure.LastResolvedOccurrence);
        Assert.Equal(schedule.Version, afterFailure.Version);
        Assert.Equal(0, (await _user.ListTransactionsAsync()).TotalCount);

        await _user.CreateTransactionAsync(TransactionType.Income, 100m, _today, _cash.Id, categoryId: _salary.Id);
        var funded = await GetAsync(schedule.Id);
        Assert.Null(funded.BlockedReason);
        var result = await ResolveAsync(funded);
        Assert.Equal(OccurrenceResultStatus.Generated, result.Status);
        Assert.Equal(0m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
    }

    [Fact]
    public async Task Pause_resume_and_cancel_are_owner_controlled_and_do_not_post_transactions()
    {
        var schedule = await CreateAsync();
        var paused = await LifecycleAsync(schedule, "pause");
        Assert.Equal(RecurringStatus.Paused, paused.Status);
        Assert.Equal(OccurrenceResultStatus.NotDue, (await RunAutomaticAsync(paused)).Status);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{Root}/{paused.Id}/generate",
            new ResolveRecurringOccurrenceRequest(_today, paused.Version)));

        var resumed = await LifecycleAsync(paused, "resume");
        Assert.Equal(_today, resumed.NextOccurrenceDate);
        var cancelled = await LifecycleAsync(resumed, "cancel");
        Assert.Equal(RecurringStatus.Cancelled, cancelled.Status);
        Assert.Null(cancelled.NextOccurrenceDate);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{Root}/{cancelled.Id}/resume",
            new RecurringLifecycleRequest(cancelled.Version)));
        Assert.Equal(0, (await _user.ListTransactionsAsync()).TotalCount);
    }

    [Fact]
    public async Task End_date_is_inclusive_and_completes_after_final_occurrence()
    {
        var schedule = await CreateAsync(Request(end: _today));
        var result = await ResolveAsync(schedule);
        Assert.Equal(RecurringStatus.Completed, result.Schedule.Status);
        Assert.Null(result.Schedule.NextOccurrenceDate);
    }

    [Fact]
    public async Task Future_dates_and_archived_references_are_not_generated()
    {
        var future = await CreateAsync(Request(start: _today.AddDays(1)));
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{Root}/{future.Id}/generate",
            new ResolveRecurringOccurrenceRequest(future.NextOccurrenceDate!.Value, future.Version)));

        var due = await CreateAsync();
        Assert.Equal(HttpStatusCode.OK, await _user.StatusAsync(HttpMethod.Post, $"/api/v1/categories/{_food.Id}/archive"));
        Assert.Equal(RecurringBlockReason.CategoryUnavailable, (await GetAsync(due.Id)).BlockedReason);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{Root}/{due.Id}/generate",
            new ResolveRecurringOccurrenceRequest(_today, due.Version)));
        Assert.Equal(_today, (await GetAsync(due.Id)).NextOccurrenceDate);
        Assert.Equal(0, (await _user.ListTransactionsAsync()).TotalCount);
    }

    [Fact]
    public async Task Archived_account_is_reported_for_due_schedules_in_list_and_detail()
    {
        var due = await CreateAsync();
        var future = await CreateAsync(Request(start: _today.AddDays(1)));
        Assert.Equal(HttpStatusCode.OK, await _user.StatusAsync(HttpMethod.Post, $"/api/v1/accounts/{_cash.Id}/archive"));

        Assert.Equal(RecurringBlockReason.AccountUnavailable, (await GetAsync(due.Id)).BlockedReason);
        var list = await _user.GetAsync<IReadOnlyList<RecurringTransactionResponse>>(Root);
        Assert.Equal(RecurringBlockReason.AccountUnavailable, list.Single(item => item.Id == due.Id).BlockedReason);
        Assert.Null(list.Single(item => item.Id == future.Id).BlockedReason);
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, $"{Root}/{due.Id}/generate",
            new ResolveRecurringOccurrenceRequest(_today, due.Version)));
        Assert.Equal(_today, (await GetAsync(due.Id)).NextOccurrenceDate);
        Assert.Empty((await _user.ListTransactionsAsync()).Items);
    }

    [Fact]
    public async Task Other_owners_cannot_read_change_or_generate_a_schedule()
    {
        var schedule = await CreateAsync();
        await using var other = await TestApiClient.CreateAsync(factory, "recurring-other");

        Assert.Empty(await other.GetAsync<IReadOnlyList<RecurringTransactionResponse>>(Root));
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Get, $"{Root}/{schedule.Id}"));
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Post, $"{Root}/{schedule.Id}/pause",
            new RecurringLifecycleRequest(schedule.Version)));
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Post, $"{Root}/{schedule.Id}/generate",
            new ResolveRecurringOccurrenceRequest(_today, schedule.Version)));
        Assert.Equal(HttpStatusCode.NotFound, await other.StatusAsync(HttpMethod.Post, Root, Request()));
        Assert.Equal(0, (await _user.ListTransactionsAsync()).TotalCount);
    }

    [Fact]
    public async Task Transfers_and_wrong_type_categories_are_refused()
    {
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, Root, Request(type: TransactionType.Transfer)));
        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(HttpMethod.Post, Root, Request(category: _salary.Id)));
    }

    [Fact]
    public async Task Simultaneous_approvals_cannot_post_twice()
    {
        var schedule = await CreateAsync();
        var request = new ResolveRecurringOccurrenceRequest(_today, schedule.Version);
        var url = $"{Root}/{schedule.Id}/generate";
        var responses = await Task.WhenAll(
            _user.SendAsync(HttpMethod.Post, url, request),
            _user.SendAsync(HttpMethod.Post, url, request));
        try
        {
            Assert.Contains(responses, response => response.StatusCode == HttpStatusCode.OK);
            Assert.All(responses, response => Assert.True(
                response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Conflict));
            var transactions = (await _user.ListTransactionsAsync()).Items;
            Assert.Equal(schedule.Id, Assert.Single(transactions).RecurringTransactionId);
            Assert.Equal(900m, (await _user.GetBalanceAsync(_cash.Id)).Balance);
        }
        finally
        {
            foreach (var response in responses)
                response.Dispose();
        }
    }

    [Fact]
    public async Task Database_unique_index_rejects_a_second_entry_for_same_occurrence()
    {
        var schedule = await CreateAsync();
        var result = await ResolveAsync(schedule);
        var duplicateId = Guid.NewGuid();
        var state = await TestDatabase.SqlStateAsync(() => TestDatabase.WithDbAsync(factory, db =>
            db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO "Transactions" ("Id", "UserId", "Type", "Amount", "TransactionDate", "SourceAccountId",
                    "DestinationAccountId", "CategoryId", "Description", "Merchant", "CreatedAtUtc", "UpdatedAtUtc",
                    "ImportBatchId", "RecurringTransactionId", "RecurringOccurrenceDate")
                SELECT {duplicateId}, "UserId", "Type", "Amount", "TransactionDate", "SourceAccountId",
                    "DestinationAccountId", "CategoryId", "Description", "Merchant", "CreatedAtUtc", "UpdatedAtUtc",
                    "ImportBatchId", "RecurringTransactionId", "RecurringOccurrenceDate"
                FROM "Transactions" WHERE "Id" = {result.TransactionId!.Value}
                """)));

        Assert.Equal("23505", state);
        Assert.Equal(1, (await _user.ListTransactionsAsync()).TotalCount);
    }
}
