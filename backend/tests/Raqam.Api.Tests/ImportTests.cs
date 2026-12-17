using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Raqam.Application.Accounts;
using Raqam.Application.Categories;
using Raqam.Application.Common;
using Raqam.Application.Imports;
using Raqam.Domain.Categories;
using Raqam.Domain.Imports;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Api.Tests;

/// <summary>
/// M6 CSV import (D056 to D060): upload, mapping, review, confirm and cancel, using the made-up statements in
/// <c>docs/samples/</c>. Their dates are in September 2025, so none is in the future.
/// </summary>
public class ImportTests(ApiFactory factory)
    : IClassFixture<ApiFactory>, IAsyncLifetime
{
    private const string Signed = "signed-amounts.csv";
    private const string DebitCredit = "debit-credit.csv";
    private const string September = "from=2025-09-01&to=2025-09-30";

    private static readonly ImportMapping SignedMapping = new(
        HeaderRow: 3, DateColumn: 0, DateFormat: "d/M/yyyy", DescriptionColumn: 1, ReferenceColumn: 2,
        AmountLayout: AmountLayout.Signed, AmountColumn: 3, DebitColumn: null, CreditColumn: null,
        InvertSign: false, DecimalSeparator: '.');

    private static readonly ImportMapping DebitCreditMapping = new(
        HeaderRow: 1, DateColumn: 0, DateFormat: "d-MMM-yyyy", DescriptionColumn: 1, ReferenceColumn: 2,
        AmountLayout: AmountLayout.DebitCredit, AmountColumn: null, DebitColumn: 3, CreditColumn: 4,
        InvertSign: false, DecimalSeparator: '.');

    private TestApiClient _user = null!;
    private AccountResponse _bank = null!;
    private CategoryResponse _food = null!;
    private CategoryResponse _salary = null!;

    public async Task InitializeAsync()
    {
        _user = await TestApiClient.CreateAsync(factory, "imports");
        _bank = await _user.CreateAccountAsync("Import bank", 20_000m);
        _food = await _user.CreateCategoryAsync("Import food", CategoryType.Expense);
        _salary = await _user.CreateCategoryAsync("Import salary", CategoryType.Income);
    }

    public async Task DisposeAsync() => await _user.DisposeAsync();

    // ---- Upload ----------------------------------------------------------------------------

    [Fact]
    public async Task The_options_list_the_date_layouts_and_limits()
    {
        var options = await _user.GetAsync<ImportOptionsResponse>("/api/v1/imports/options");

        Assert.Contains(options.DateFormats, f => f.Format == "d/M/yyyy");
        Assert.Equal(CsvReader.MaxBytes, options.MaxFileBytes);
        Assert.Equal(5000, options.MaxRows);
    }

    [Fact]
    public async Task An_upload_keeps_the_lines_and_guesses_the_header_row_without_creating_transactions()
    {
        var batch = await UploadSampleAsync(Signed);

        Assert.Equal(ImportBatchStatus.Uploaded, batch.Status);
        Assert.Equal(Signed, batch.OriginalFileName);
        Assert.Equal(3, batch.GuessedHeaderRow);
        Assert.Equal(4, batch.ColumnCount);
        Assert.Equal(11, batch.Sample.Count);
        Assert.Null(batch.Mapping);
        Assert.Null(batch.SuggestedMapping);
        Assert.Null(batch.Counts);
        Assert.Equal(0, await TransactionCountAsync());

        var history = await _user.GetAsync<IReadOnlyList<ImportBatchSummary>>("/api/v1/imports");
        Assert.Equal(batch.Id, Assert.Single(history).Id);
    }

    [Fact]
    public async Task Files_that_are_not_a_usable_csv_are_refused_and_nothing_is_stored()
    {
        var files = new (string Label, byte[] Content, string Message)[]
        {
            ("zip (xlsx)", new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x14, 0x00 }, "not a CSV text file"),
            ("pdf", Encoding.ASCII.GetBytes("%PDF-1.7 made up"), "not a CSV text file"),
            ("not UTF-8", Encoding.Latin1.GetBytes("Date,Description,Amount\n01/09/2025,Café,-5\n"), "not UTF-8"),
            ("header only", Encoding.UTF8.GetBytes("Date,Description,Amount\n"), "at least one row"),
            ("too large", Encoding.ASCII.GetBytes(new string('a', CsvReader.MaxBytes + 1)), "larger than"),
        };

        foreach (var (label, content, message) in files)
        {
            using var response = await _user.UploadStatementAsync(_bank.Id, content);
            var body = await response.Content.ReadAsStringAsync();

            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{label}: got {(int)response.StatusCode}. {body}");
            Assert.True(body.Contains(message), $"{label}: expected \"{message}\" in {body}");
        }

        Assert.Empty(await _user.GetAsync<IReadOnlyList<ImportBatchSummary>>("/api/v1/imports"));
    }

    [Fact]
    public async Task An_upload_without_a_csrf_token_is_refused()
    {
        using var response = await _user.UploadStatementAsync(_bank.Id, Sample(Signed), Signed, sendCsrfToken: false);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("CSRF", await response.Content.ReadAsStringAsync());
    }

    // ---- Mapping and review ----------------------------------------------------------------

    [Fact]
    public async Task Applying_a_mapping_explains_invalid_rows_and_flags_a_repeat_inside_the_file()
    {
        var batch = await MapAsync(await UploadSampleAsync(Signed), SignedMapping);

        Assert.Equal(ImportBatchStatus.Previewed, batch.Status);
        Assert.Equal(8, batch.TotalRows);
        Assert.Equal(3, batch.InvalidRows);
        Assert.Equal(1, batch.DuplicateRows);
        Assert.Equal(new ImportRowCounts(4, 3, 1, 4, 4), batch.Counts);

        var rows = await RowsAsync(batch.Id);
        Assert.Equal(Enumerable.Range(4, 8), rows.Select(r => r.RowNumber));

        var salary = Row(rows, 4);
        Assert.Equal(TransactionType.Income, salary.Type);
        Assert.Equal(150_000m, salary.Amount);
        Assert.Equal(new DateOnly(2025, 9, 1), salary.Date);

        var grocery = Row(rows, 5);
        Assert.Equal(TransactionType.Expense, grocery.Type);
        Assert.Equal(4_500.50m, grocery.Amount);

        var repeat = Row(rows, 7);
        Assert.Equal(ImportRowStatus.PossibleDuplicate, repeat.Status);
        Assert.Equal("Same as row 6 in this file.", repeat.Message);
        Assert.False(repeat.Included);

        Assert.Contains("does not match", Row(rows, 8).Message);
        Assert.Contains("is not a number", Row(rows, 9).Message);
        Assert.Equal("The description is missing.", Row(rows, 10).Message);
    }

    [Fact]
    public async Task The_debit_and_credit_layout_reads_direction_from_the_column()
    {
        var batch = await MapAsync(await UploadSampleAsync(DebitCredit), DebitCreditMapping);

        Assert.Equal(new ImportRowCounts(3, 2, 0, 3, 3), batch.Counts);

        var rows = await RowsAsync(batch.Id);
        Assert.Equal((TransactionType.Income, 50_000m), (Row(rows, 2).Type!.Value, Row(rows, 2).Amount!.Value));
        Assert.Equal((TransactionType.Expense, 10_000m), (Row(rows, 3).Type!.Value, Row(rows, 3).Amount!.Value));
        Assert.Equal("Both the debit and the credit column have an amount.", Row(rows, 4).Message);
        Assert.Equal("The amount cannot be zero.", Row(rows, 5).Message);
        Assert.Equal(1_250.75m, Row(rows, 6).Amount);
    }

    [Fact]
    public async Task A_row_matching_a_recorded_transaction_is_flagged_as_a_possible_duplicate()
    {
        await _user.CreateTransactionAsync(
            TransactionType.Expense, 4_500.50m, new DateOnly(2025, 9, 3), _bank.Id,
            categoryId: _food.Id, description: "Grocery store");

        var batch = await MapAsync(await UploadSampleAsync(Signed), SignedMapping);

        var grocery = Row(await RowsAsync(batch.Id), 5);
        Assert.Equal(ImportRowStatus.PossibleDuplicate, grocery.Status);
        Assert.Equal("Looks like a transaction you already recorded on 3 Sep 2025.", grocery.Message);
        Assert.False(grocery.Included);
    }

    [Fact]
    public async Task A_bulk_category_must_fit_every_chosen_row_or_none_changes()
    {
        var batch = await MapAsync(await UploadSampleAsync(Signed), SignedMapping);
        var rows = await RowsAsync(batch.Id);
        var everything = new[] { Row(rows, 4).Id, Row(rows, 5).Id };

        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(
            HttpMethod.Patch, $"/api/v1/imports/{batch.Id}/rows",
            new UpdateImportRowsRequest(everything, null, _food.Id, false)));
        Assert.All(await RowsAsync(batch.Id), r => Assert.Null(r.CategoryId));

        var counts = await UpdateAsync(batch.Id, [Row(rows, 5).Id, Row(rows, 6).Id, Row(rows, 11).Id], categoryId: _food.Id);
        Assert.Equal(1, counts.NeedsCategory);

        var waiting = await RowsAsync(batch.Id, "needsCategory=true");
        Assert.Equal(4, Assert.Single(waiting).RowNumber);
    }

    [Fact]
    public async Task An_invalid_row_cannot_be_included()
    {
        var batch = await MapAsync(await UploadSampleAsync(Signed), SignedMapping);
        var invalid = Row(await RowsAsync(batch.Id), 8);

        Assert.Equal(HttpStatusCode.BadRequest, await _user.StatusAsync(
            HttpMethod.Patch, $"/api/v1/imports/{batch.Id}/rows",
            new UpdateImportRowsRequest([invalid.Id], true, null, false)));
    }

    [Fact]
    public async Task Dates_that_fit_two_layouts_come_with_a_warning()
    {
        var content = Encoding.UTF8.GetBytes("Date,Description,Amount\n01/02/2025,Tea,-50\n03/04/2025,Bus,-80\n");
        var uploaded = await UploadAsync(_bank.Id, content, "ambiguous.csv");

        var batch = await MapAsync(uploaded, SignedMapping with { HeaderRow = 1, ReferenceColumn = null, AmountColumn = 2 });

        Assert.Contains("could be read as", Assert.Single(batch.Warnings));
    }

    // ---- Confirm ---------------------------------------------------------------------------

    [Fact]
    public async Task Confirm_is_refused_while_a_selected_row_has_no_category()
    {
        var batch = await MapAsync(await UploadSampleAsync(Signed), SignedMapping);

        using var response = await _user.SendAsync(HttpMethod.Post, $"/api/v1/imports/{batch.Id}/confirm");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("4 selected rows need a category.", await response.Content.ReadAsStringAsync());
        Assert.Equal(0, await TransactionCountAsync());
    }

    [Fact]
    public async Task Confirm_before_a_mapping_is_applied_is_refused()
    {
        var batch = await UploadSampleAsync(Signed);

        Assert.Equal(HttpStatusCode.BadRequest,
            await _user.StatusAsync(HttpMethod.Post, $"/api/v1/imports/{batch.Id}/confirm"));
    }

    [Fact]
    public async Task Confirm_creates_the_approved_rows_once_however_often_it_is_repeated()
    {
        var batch = await ReadyAsync(Signed, SignedMapping);

        var first = await ConfirmAsync(batch.Id);
        var second = await ConfirmAsync(batch.Id);

        Assert.Equal(ImportBatchStatus.Confirmed, first.Status);
        Assert.Equal(4, first.ImportedRows);
        Assert.Equal(4, second.ImportedRows);
        Assert.Equal(first.ConfirmedAtUtc!.Value, second.ConfirmedAtUtc!.Value, TimeSpan.FromMilliseconds(1));
        Assert.Equal(4, await TransactionCountAsync());
        Assert.Equal(4, await TestDatabase.WithDbAsync(factory,
            db => db.Transactions.CountAsync(t => t.ImportBatchId == batch.Id)));

        // 20,000 + 150,000 - 4,500.50 - 7,200 - 1,000
        var balance = await _user.GetBalanceAsync(_bank.Id);
        Assert.Equal(157_299.50m, balance.Balance);

        // A confirmed import can no longer be changed or cancelled.
        Assert.Equal(HttpStatusCode.Conflict,
            await _user.StatusAsync(HttpMethod.Put, $"/api/v1/imports/{batch.Id}/mapping", SignedMapping));
        Assert.Equal(HttpStatusCode.Conflict,
            await _user.StatusAsync(HttpMethod.Post, $"/api/v1/imports/{batch.Id}/cancel"));
    }

    [Fact]
    public async Task The_same_file_again_is_recognised_remembers_the_mapping_and_flags_every_row()
    {
        await ConfirmAsync((await ReadyAsync(Signed, SignedMapping)).Id);

        var again = await UploadSampleAsync(Signed);
        Assert.NotNull(again.PreviouslyImportedAtUtc);
        Assert.Equal(SignedMapping, again.SuggestedMapping);

        var mapped = await MapAsync(again, again.SuggestedMapping!);
        Assert.Equal(new ImportRowCounts(0, 3, 5, 0, 0), mapped.Counts);

        using var response = await _user.SendAsync(HttpMethod.Post, $"/api/v1/imports/{again.Id}/confirm");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("No rows are selected", await response.Content.ReadAsStringAsync());
        Assert.Equal(4, await TransactionCountAsync());
    }

    [Fact]
    public async Task A_batch_that_ends_above_zero_passes_even_when_a_withdrawal_comes_first()
    {
        var empty = await _user.CreateAccountAsync("Import empty", 0m);
        var batch = await ReadyAsync(empty.Id, "Date,Description,Amount\n01/09/2025,Rent,-500\n02/09/2025,Pay,800\n");

        await ConfirmAsync(batch.Id);

        Assert.Equal(300m, (await _user.GetBalanceAsync(empty.Id)).Balance);
    }

    [Fact]
    public async Task A_batch_that_would_end_below_zero_is_refused_as_a_whole()
    {
        var empty = await _user.CreateAccountAsync("Import short", 0m);
        var batch = await ReadyAsync(empty.Id, "Date,Description,Amount\n01/09/2025,Pay,100\n02/09/2025,Rent,-500\n");

        using var response = await _user.SendAsync(HttpMethod.Post, $"/api/v1/imports/{batch.Id}/confirm");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("below zero", await response.Content.ReadAsStringAsync());
        Assert.Equal(0, await TransactionCountAsync());
        Assert.Equal(ImportBatchStatus.Previewed, (await GetBatchAsync(batch.Id)).Status);
    }

    // ---- Cancel ----------------------------------------------------------------------------

    [Fact]
    public async Task Cancel_deletes_the_rows_can_be_repeated_and_blocks_confirm()
    {
        var batch = await ReadyAsync(Signed, SignedMapping);
        var url = $"/api/v1/imports/{batch.Id}";

        var cancelled = await _user.SendAsync<ImportBatchResponse>(HttpMethod.Post, $"{url}/cancel", null, HttpStatusCode.OK);

        Assert.Equal(ImportBatchStatus.Cancelled, cancelled.Status);
        Assert.Empty(await RowsAsync(batch.Id));
        Assert.Equal(0, await TestDatabase.WithDbAsync(factory,
            db => db.ImportRows.CountAsync(r => r.ImportBatchId == batch.Id)));
        Assert.Equal(HttpStatusCode.OK, await _user.StatusAsync(HttpMethod.Post, $"{url}/cancel"));
        Assert.Equal(HttpStatusCode.Conflict, await _user.StatusAsync(HttpMethod.Post, $"{url}/confirm"));
        Assert.Equal(0, await TransactionCountAsync());
    }

    // ---- Owner scoping ---------------------------------------------------------------------

    [Fact]
    public async Task Another_users_import_account_and_category_are_not_found()
    {
        await using var bob = await TestApiClient.CreateAsync(factory, "imports-bob");
        var batch = await MapAsync(await UploadSampleAsync(Signed), SignedMapping);
        var rowId = Row(await RowsAsync(batch.Id), 5).Id;
        var url = $"/api/v1/imports/{batch.Id}";

        var attempts = new (HttpMethod Method, string Url, object? Body)[]
        {
            (HttpMethod.Get, url, null),
            (HttpMethod.Get, $"{url}/rows", null),
            (HttpMethod.Put, $"{url}/mapping", SignedMapping),
            (HttpMethod.Patch, $"{url}/rows", new UpdateImportRowsRequest([rowId], false, null, false)),
            (HttpMethod.Post, $"{url}/confirm", null),
            (HttpMethod.Post, $"{url}/cancel", null),
        };

        foreach (var (method, address, body) in attempts)
        {
            var status = await bob.StatusAsync(method, address, body);
            Assert.True(status == HttpStatusCode.NotFound, $"{method} {address}: got {(int)status}");
        }

        using var upload = await bob.UploadStatementAsync(_bank.Id, Sample(Signed), Signed);
        Assert.Equal(HttpStatusCode.NotFound, upload.StatusCode);
        Assert.Empty(await bob.GetAsync<IReadOnlyList<ImportBatchSummary>>("/api/v1/imports"));

        // Bob's own rows cannot take Alice's category.
        var bobBank = await bob.CreateAccountAsync("Bob bank", 0m);
        using var bobUpload = await bob.UploadStatementAsync(bobBank.Id, Sample(Signed), Signed);
        var bobBatch = await ReadAsync<ImportBatchResponse>(bobUpload, HttpStatusCode.Created);
        await bob.SendAsync<ImportBatchResponse>(
            HttpMethod.Put, $"/api/v1/imports/{bobBatch.Id}/mapping", SignedMapping, HttpStatusCode.OK);
        var bobRows = await bob.GetAsync<PagedResult<ImportRowResponse>>($"/api/v1/imports/{bobBatch.Id}/rows");

        Assert.Equal(HttpStatusCode.NotFound, await bob.StatusAsync(
            HttpMethod.Patch, $"/api/v1/imports/{bobBatch.Id}/rows",
            new UpdateImportRowsRequest([Row(bobRows.Items, 5).Id], null, _food.Id, false)));

        Assert.Equal(ImportBatchStatus.Previewed, (await GetBatchAsync(batch.Id)).Status);
    }

    // ---- Helpers ---------------------------------------------------------------------------

    /// <summary>Reads a made-up statement from <c>docs/samples/</c>, found by walking up from the test binaries.</summary>
    private static byte[] Sample(string name)
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            var path = Path.Combine(folder.FullName, "docs", "samples", name);

            if (File.Exists(path))
                return File.ReadAllBytes(path);
        }

        throw new FileNotFoundException($"docs/samples/{name} was not found above the test folder.");
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"Got {(int)response.StatusCode}, expected {(int)expected}. Body: {text}");
        return JsonSerializer.Deserialize<T>(text, TestApiClient.Json)!;
    }

    private async Task<ImportBatchResponse> UploadAsync(Guid accountId, byte[] content, string name)
    {
        using var response = await _user.UploadStatementAsync(accountId, content, name);
        return await ReadAsync<ImportBatchResponse>(response, HttpStatusCode.Created);
    }

    private Task<ImportBatchResponse> UploadSampleAsync(string name) => UploadAsync(_bank.Id, Sample(name), name);

    private Task<ImportBatchResponse> MapAsync(ImportBatchResponse batch, ImportMapping mapping) =>
        _user.SendAsync<ImportBatchResponse>(
            HttpMethod.Put, $"/api/v1/imports/{batch.Id}/mapping", mapping, HttpStatusCode.OK);

    private Task<ImportBatchResponse> GetBatchAsync(Guid id) =>
        _user.GetAsync<ImportBatchResponse>($"/api/v1/imports/{id}");

    private Task<ImportBatchResponse> ConfirmAsync(Guid id) =>
        _user.SendAsync<ImportBatchResponse>(
            HttpMethod.Post, $"/api/v1/imports/{id}/confirm", null, HttpStatusCode.OK);

    private async Task<IReadOnlyList<ImportRowResponse>> RowsAsync(Guid id, string query = "") =>
        (await _user.GetAsync<PagedResult<ImportRowResponse>>(
            $"/api/v1/imports/{id}/rows" + (query.Length == 0 ? "" : "?" + query))).Items.ToList();

    private static ImportRowResponse Row(IEnumerable<ImportRowResponse> rows, int number) =>
        rows.Single(r => r.RowNumber == number);

    private Task<ImportRowCounts> UpdateAsync(Guid id, Guid[] rowIds, Guid categoryId) =>
        _user.SendAsync<ImportRowCounts>(
            HttpMethod.Patch, $"/api/v1/imports/{id}/rows",
            new UpdateImportRowsRequest(rowIds, null, categoryId, false), HttpStatusCode.OK);

    /// <summary>Gives every included row a category of the right type, so the batch can be confirmed.</summary>
    private async Task CategoriseAsync(Guid id)
    {
        var included = (await RowsAsync(id)).Where(r => r.Included).ToList();

        foreach (var group in included.GroupBy(r => r.Type))
        {
            var category = group.Key == TransactionType.Income ? _salary : _food;
            await UpdateAsync(id, group.Select(r => r.Id).ToArray(), category.Id);
        }
    }

    private async Task<ImportBatchResponse> ReadyAsync(string sample, ImportMapping mapping)
    {
        var batch = await MapAsync(await UploadSampleAsync(sample), mapping);
        await CategoriseAsync(batch.Id);
        return batch;
    }

    /// <summary>A ready batch from a three-column <c>Date,Description,Amount</c> text.</summary>
    private async Task<ImportBatchResponse> ReadyAsync(Guid accountId, string csv)
    {
        var uploaded = await UploadAsync(accountId, Encoding.UTF8.GetBytes(csv), "inline.csv");
        var batch = await MapAsync(uploaded, SignedMapping with { HeaderRow = 1, ReferenceColumn = null, AmountColumn = 2 });
        await CategoriseAsync(batch.Id);
        return batch;
    }

    private async Task<int> TransactionCountAsync() =>
        (await _user.ListTransactionsAsync(September)).TotalCount;
}
