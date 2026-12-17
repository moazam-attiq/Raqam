using Raqam.Domain.Common;
using Raqam.Domain.Imports;
using Xunit;

namespace Raqam.Domain.Tests;

public class ImportMappingTests
{
    private static ImportMapping Valid() =>
        new(1, 0, "d/M/yyyy", 1, null, AmountLayout.Signed, 2, null, null, false, '.');

    [Fact]
    public void A_complete_signed_mapping_passes()
    {
        Valid().EnsureComplete(3);
    }

    [Fact]
    public void A_complete_debit_credit_mapping_with_a_reference_passes()
    {
        var mapping = new ImportMapping(2, 0, "yyyy-M-d", 1, 4, AmountLayout.DebitCredit, null, 2, 3, false, ',');

        mapping.EnsureComplete(5);
    }

    [Fact]
    public void The_extra_columns_of_the_other_layout_are_ignored()
    {
        Valid().EnsureComplete(3);
        (Valid() with { DebitColumn = 99, CreditColumn = 99 }).EnsureComplete(3);
    }

    public static TheoryData<ImportMapping, string> Broken => new()
    {
        { Valid() with { HeaderRow = 0 }, "header row" },
        { Valid() with { DateColumn = null }, "Choose the date column." },
        { Valid() with { DescriptionColumn = null }, "Choose the description column." },
        { Valid() with { AmountColumn = null }, "Choose the amount column." },
        { Valid() with { DateColumn = 3 }, "The date column is not in the file." },
        { Valid() with { DateColumn = -1 }, "The date column is not in the file." },
        { Valid() with { DateFormat = null }, "Choose how the dates are written." },
        { Valid() with { DateFormat = "dd/MM/yy" }, "Choose how the dates are written." },
        { Valid() with { DescriptionColumn = 0 }, "Each field needs its own column." },
        { Valid() with { ReferenceColumn = 2 }, "Each field needs its own column." },
        { Valid() with { DecimalSeparator = ';' }, "decimal mark" },
        { Valid() with { AmountLayout = AmountLayout.DebitCredit, DebitColumn = 2, CreditColumn = null }, "Choose the credit column." },
        { Valid() with { AmountLayout = AmountLayout.DebitCredit, DebitColumn = 2, CreditColumn = 2 }, "Each field needs its own column." },
    };

    [Theory]
    [MemberData(nameof(Broken))]
    public void An_incomplete_or_inconsistent_mapping_is_refused(ImportMapping mapping, string messagePart)
    {
        var error = Assert.Throws<DomainException>(() => mapping.EnsureComplete(3));

        Assert.Contains(messagePart, error.Message);
    }

    [Fact]
    public void A_mapping_survives_being_stored_as_json()
    {
        var mapping = new ImportMapping(3, 0, "d MMM yyyy", 1, 4, AmountLayout.DebitCredit, null, 2, 3, true, ',');

        Assert.Equal(mapping, ImportMapping.FromJson(mapping.ToJson()));
    }

    [Fact]
    public void Missing_json_means_no_mapping()
    {
        Assert.Null(ImportMapping.FromJson(null));
        Assert.Null(ImportMapping.FromJson(" "));
    }

    private static readonly string[] Header = ["Txn Date", "Narration", "Withdrawal", "Deposit", "Ref No"];

    [Fact]
    public void A_saved_mapping_finds_its_columns_by_name_even_when_they_move()
    {
        var mapping = new ImportMapping(1, 0, "d/M/yyyy", 1, 4, AmountLayout.DebitCredit, null, 2, 3, false, '.');
        var saved = SavedMapping.From(mapping, Header);

        string[] reordered = ["Ref No", "Deposit", "Withdrawal", "Narration", "TXN DATE"];
        var resolved = saved.Resolve(reordered);

        Assert.Equal(4, resolved.DateColumn);
        Assert.Equal(3, resolved.DescriptionColumn);
        Assert.Equal(0, resolved.ReferenceColumn);
        Assert.Equal(2, resolved.DebitColumn);
        Assert.Equal(1, resolved.CreditColumn);
        Assert.Equal("d/M/yyyy", resolved.DateFormat);
        Assert.Equal(AmountLayout.DebitCredit, resolved.AmountLayout);
    }

    [Fact]
    public void A_saved_column_missing_from_the_new_file_is_left_empty()
    {
        var mapping = new ImportMapping(1, 0, "d/M/yyyy", 1, null, AmountLayout.Signed, 2, null, null, true, ',');
        var saved = SavedMapping.From(mapping, ["Date", "Details", "Amount"]);

        var resolved = saved.Resolve(["Date", "Details", "Value"]);

        Assert.Equal(0, resolved.DateColumn);
        Assert.Equal(1, resolved.DescriptionColumn);
        Assert.Null(resolved.AmountColumn);
        Assert.True(resolved.InvertSign);
        Assert.Equal(',', resolved.DecimalSeparator);
    }

    [Fact]
    public void A_saved_mapping_survives_being_stored_as_json()
    {
        var saved = SavedMapping.From(Valid(), ["Date", "Details", "Amount"]);

        Assert.Equal(saved, SavedMapping.FromJson(saved.ToJson()));
    }

    [Fact]
    public void The_header_is_the_first_widest_line_below_the_account_details()
    {
        var records = new List<IReadOnlyList<string>>
        {
            new[] { "Account Statement" },
            new[] { "Customer", "Ali" },
            new[] { "" },
            new[] { "Date", "Details", "Amount" },
            new[] { "01/01/2026", "Rent", "-5000" },
        };

        Assert.Equal(4, ImportHeader.Guess(records));
    }

    [Fact]
    public void The_header_defaults_to_the_first_line()
    {
        Assert.Equal(1, ImportHeader.Guess(new List<IReadOnlyList<string>>()));
        Assert.Equal(1, ImportHeader.Guess(new List<IReadOnlyList<string>> { new[] { "only" } }));
    }
}
