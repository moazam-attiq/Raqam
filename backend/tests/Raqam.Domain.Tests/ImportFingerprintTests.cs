using Raqam.Domain.Imports;
using Raqam.Domain.Transactions;
using Xunit;

namespace Raqam.Domain.Tests;

public class ImportFingerprintTests
{
    private static readonly Guid Account = Guid.NewGuid();
    private static readonly DateOnly Date = new(2026, 11, 5);

    private static string Make(
        Guid? account = null, DateOnly? date = null, string amount = "450.50",
        TransactionType type = TransactionType.Expense, string description = "Coffee Shop", string? reference = null) =>
        ImportFingerprint.Compute(account ?? Account, date ?? Date, TestData.Amount(amount), type, description, reference);

    [Fact]
    public void The_same_line_has_the_same_fingerprint()
    {
        Assert.Equal(Make(), Make());
    }

    [Fact]
    public void It_is_64_lowercase_hex_characters()
    {
        var fingerprint = Make();

        Assert.Equal(64, fingerprint.Length);
        Assert.Equal(fingerprint.ToLowerInvariant(), fingerprint);
        Assert.All(fingerprint, ch => Assert.True(Uri.IsHexDigit(ch)));
    }

    [Fact]
    public void Case_and_spacing_of_the_description_do_not_matter()
    {
        Assert.Equal(Make(), Make(description: "  COFFEE   shop "));
    }

    [Fact]
    public void An_amount_written_with_fewer_decimals_is_the_same_amount()
    {
        Assert.Equal(Make(amount: "450"), Make(amount: "450.00"));
    }

    [Fact]
    public void Any_other_difference_changes_it()
    {
        var baseline = Make();

        Assert.NotEqual(baseline, Make(account: Guid.NewGuid()));
        Assert.NotEqual(baseline, Make(date: new DateOnly(2026, 11, 6)));
        Assert.NotEqual(baseline, Make(amount: "450.51"));
        Assert.NotEqual(baseline, Make(type: TransactionType.Income));
        Assert.NotEqual(baseline, Make(description: "Tea Shop"));
        Assert.NotEqual(baseline, Make(reference: "TXN-1"));
    }

    [Fact]
    public void Normalize_collapses_spaces_and_lowercases()
    {
        Assert.Equal("coffee shop dha", ImportFingerprint.Normalize("  Coffee \t Shop   DHA "));
        Assert.Equal(string.Empty, ImportFingerprint.Normalize(null));
        Assert.Equal(string.Empty, ImportFingerprint.Normalize("   "));
    }
}
