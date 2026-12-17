using Raqam.Domain.Accounts;
using Raqam.Domain.Common;
using Raqam.Domain.Imports;
using Xunit;

namespace Raqam.Domain.Tests;

public class ImportBatchTests
{
    private static readonly string Hash = new('a', 64);
    private static readonly ImportMapping Mapping =
        new(1, 0, "d/M/yyyy", 1, null, AmountLayout.Signed, 2, null, null, false, '.');

    private readonly Guid _userId = TestData.NewUserId();

    private ImportBatch NewBatch(string? fileName = "statement.csv") =>
        ImportBatch.Create(_userId, TestData.NewAccount(_userId), fileName, Hash, TestData.Now);

    private static ImportBatch Previewed(ImportBatch batch)
    {
        batch.ApplyMapping(Mapping, 10, 2, 1, TestData.Later);
        return batch;
    }

    [Fact]
    public void A_new_batch_is_uploaded_for_the_owners_account()
    {
        var account = TestData.NewAccount(_userId);

        var batch = ImportBatch.Create(_userId, account, "march.csv", Hash.ToUpperInvariant(), TestData.Now);

        Assert.NotEqual(Guid.Empty, batch.Id);
        Assert.Equal(_userId, batch.UserId);
        Assert.Equal(account.Id, batch.AccountId);
        Assert.Equal("march.csv", batch.OriginalFileName);
        Assert.Equal(Hash, batch.FileHash);
        Assert.Equal(ImportBatchStatus.Uploaded, batch.Status);
        Assert.Null(batch.GetMapping());
        Assert.Equal(0, batch.TotalRows);
        Assert.Null(batch.ConfirmedAtUtc);
        Assert.Equal(TestData.Now, batch.CreatedAtUtc);
    }

    [Theory]
    [InlineData("C:\\Users\\Ali\\Downloads\\march.csv", "march.csv")]
    [InlineData("/home/ali/march.csv", "march.csv")]
    [InlineData("  ", "statement.csv")]
    [InlineData(null, "statement.csv")]
    [InlineData("folder/", "statement.csv")]
    public void The_file_name_loses_any_folder_and_a_blank_one_gets_a_default(string? given, string expected)
    {
        Assert.Equal(expected, NewBatch(given).OriginalFileName);
    }

    [Fact]
    public void A_very_long_file_name_is_cut()
    {
        var batch = NewBatch(new string('n', 400));

        Assert.Equal(ImportBatch.FileNameMaxLength, batch.OriginalFileName.Length);
    }

    [Fact]
    public void Another_owners_or_an_archived_account_is_refused()
    {
        var foreign = TestData.NewAccount(TestData.NewUserId());
        var archived = TestData.NewAccount(_userId);
        archived.Archive(TestData.Later);

        Assert.Throws<DomainException>(() => ImportBatch.Create(_userId, foreign, "a.csv", Hash, TestData.Now));
        Assert.Throws<DomainException>(() => ImportBatch.Create(_userId, archived, "a.csv", Hash, TestData.Now));
    }

    [Fact]
    public void A_hash_of_the_wrong_length_is_refused()
    {
        Assert.Throws<DomainException>(() =>
            ImportBatch.Create(_userId, TestData.NewAccount(_userId), "a.csv", "abc", TestData.Now));
    }

    [Fact]
    public void Applying_a_mapping_previews_the_batch_and_records_the_counts()
    {
        var batch = NewBatch();

        batch.ApplyMapping(Mapping, 10, 2, 1, TestData.Later);

        Assert.Equal(ImportBatchStatus.Previewed, batch.Status);
        Assert.Equal(Mapping, batch.GetMapping());
        Assert.Equal(10, batch.TotalRows);
        Assert.Equal(2, batch.InvalidRows);
        Assert.Equal(1, batch.DuplicateRows);
        Assert.Equal(TestData.Later, batch.UpdatedAtUtc);
    }

    [Fact]
    public void The_mapping_can_be_applied_again_while_the_batch_is_open()
    {
        var batch = Previewed(NewBatch());

        batch.ApplyMapping(Mapping with { InvertSign = true }, 12, 0, 0, TestData.Later);

        Assert.True(batch.GetMapping()!.InvertSign);
        Assert.Equal(12, batch.TotalRows);
    }

    [Fact]
    public void Confirming_needs_a_previewed_batch()
    {
        Assert.Throws<DomainException>(() => NewBatch().Confirm(1, TestData.Later));
    }

    [Fact]
    public void Confirming_records_the_imported_count_and_time()
    {
        var batch = Previewed(NewBatch());

        batch.Confirm(7, TestData.Later);

        Assert.Equal(ImportBatchStatus.Confirmed, batch.Status);
        Assert.Equal(7, batch.ImportedRows);
        Assert.Equal(TestData.Later, batch.ConfirmedAtUtc);
    }

    [Fact]
    public void A_confirmed_batch_is_final()
    {
        var batch = Previewed(NewBatch());
        batch.Confirm(7, TestData.Later);

        Assert.Throws<DomainException>(() => batch.ApplyMapping(Mapping, 1, 0, 0, TestData.Later));
        Assert.Throws<DomainException>(() => batch.Cancel(TestData.Later));
        Assert.Throws<DomainException>(() => batch.Confirm(7, TestData.Later));
    }

    [Fact]
    public void A_batch_can_be_cancelled_before_or_after_the_preview()
    {
        var uploaded = NewBatch();
        var previewed = Previewed(NewBatch());

        uploaded.Cancel(TestData.Later);
        previewed.Cancel(TestData.Later);

        Assert.Equal(ImportBatchStatus.Cancelled, uploaded.Status);
        Assert.Equal(ImportBatchStatus.Cancelled, previewed.Status);
    }

    [Fact]
    public void A_cancelled_batch_is_final()
    {
        var batch = NewBatch();
        batch.Cancel(TestData.Later);

        Assert.Throws<DomainException>(() => batch.Cancel(TestData.Later));
        Assert.Throws<DomainException>(() => batch.ApplyMapping(Mapping, 1, 0, 0, TestData.Later));
        Assert.Throws<DomainException>(() => batch.Confirm(0, TestData.Later));
    }
}
