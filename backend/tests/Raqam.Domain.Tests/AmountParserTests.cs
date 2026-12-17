using Raqam.Domain.Imports;
using Xunit;

namespace Raqam.Domain.Tests;

public class AmountParserTests
{
    private static decimal Amount(string text) => decimal.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("1234.56", '.', "1234.56")]
    [InlineData("1,234.56", '.', "1234.56")]
    [InlineData("1,23,456.50", '.', "123456.50")]
    [InlineData("500", '.', "500")]
    [InlineData("0.01", '.', "0.01")]
    [InlineData(" 500 ", '.', "500")]
    [InlineData("Rs 1,500", '.', "1500")]
    [InlineData("Rs.1,500.00", '.', "1500.00")]
    [InlineData("PKR 2500", '.', "2500")]
    [InlineData("1.234,56", ',', "1234.56")]
    [InlineData("1234,5", ',', "1234.5")]
    [InlineData("+75", '.', "75")]
    [InlineData("-75", '.', "-75")]
    [InlineData("75-", '.', "-75")]
    [InlineData("(75.50)", '.', "-75.50")]
    [InlineData("-1,000.00", '.', "-1000.00")]
    public void Valid_amounts(string text, char separator, string expected)
    {
        Assert.Equal(AmountParseStatus.Ok, AmountParser.Parse(text, separator, out var amount));
        Assert.Equal(Amount(expected), amount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Rs")]
    public void Blank_is_empty(string? text)
    {
        Assert.Equal(AmountParseStatus.Empty, AmountParser.Parse(text, '.', out _));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("500 Dr")]
    [InlineData("12.3.4")]
    [InlineData("--5")]
    [InlineData("-(5)")]
    [InlineData("(5)-")]
    [InlineData("-5-")]
    [InlineData(".")]
    [InlineData("1e5")]
    [InlineData("5%")]
    public void Unreadable_text_is_invalid(string text)
    {
        Assert.Equal(AmountParseStatus.Invalid, AmountParser.Parse(text, '.', out _));
    }

    [Theory]
    [InlineData("10.001", '.')]
    [InlineData("1,234", ',')] // with a comma as the decimal mark this is 1.234
    public void More_than_two_decimals_is_refused_never_rounded(string text, char separator)
    {
        Assert.Equal(AmountParseStatus.TooManyDecimals, AmountParser.Parse(text, separator, out _));
    }

    [Theory]
    [InlineData("10000000000000000")]
    [InlineData("99999999999999999999999999999999")]
    public void Too_large_is_refused(string text)
    {
        Assert.Equal(AmountParseStatus.TooLarge, AmountParser.Parse(text, '.', out _));
    }

    [Fact]
    public void The_largest_storable_amount_is_accepted()
    {
        Assert.Equal(AmountParseStatus.Ok, AmountParser.Parse("9999999999999999.99", '.', out var amount));
        Assert.Equal(9_999_999_999_999_999.99m, amount);
    }

    [Fact]
    public void Zero_parses_and_is_left_to_the_caller_to_refuse()
    {
        Assert.Equal(AmountParseStatus.Ok, AmountParser.Parse("0.00", '.', out var amount));
        Assert.Equal(0m, amount);
    }
}
