using System.Globalization;
using Raqam.Domain.Common;

namespace Raqam.Domain.Imports;

public enum AmountParseStatus
{
    Ok,
    Empty,
    Invalid,
    TooManyDecimals,
    TooLarge,
}

/// <summary>
/// Reads an amount as a bank writes it (D057): thousands separators, a currency mark such as "Rs" or
/// "PKR", a leading or trailing minus, or brackets for a negative. The amount is exact and never
/// rounded: more than 2 decimals is refused (D030), and so is any other text, such as "500 Dr", whose
/// direction cannot be known from a single column. The decimal separator is chosen by the person
/// because "1,234" could mean one thousand or one and a bit.
/// </summary>
public static class AmountParser
{
    private static readonly string[] CurrencyMarks = ["pkr", "usd", "rs.", "rs", "₨", "$", "£", "€"];

    /// <summary>The value is negative for a minus sign or brackets, and is only set when the status is <see cref="AmountParseStatus.Ok"/>.</summary>
    public static AmountParseStatus Parse(string? text, char decimalSeparator, out decimal amount)
    {
        amount = 0m;

        if (string.IsNullOrWhiteSpace(text))
            return AmountParseStatus.Empty;

        var s = text.Trim().ToLowerInvariant();

        foreach (var mark in CurrencyMarks)
            s = s.Replace(mark, string.Empty, StringComparison.Ordinal);

        s = new string(s.Where(ch => !char.IsWhiteSpace(ch)).ToArray());

        if (s.Length == 0)
            return AmountParseStatus.Empty;

        var negative = false;

        if (s.Length > 2 && s[0] == '(' && s[^1] == ')')
        {
            negative = true;
            s = s[1..^1];
        }

        if (s.Length > 0 && (s[0] == '-' || s[0] == '−'))
        {
            if (negative)
                return AmountParseStatus.Invalid;

            negative = true;
            s = s[1..];
        }
        else if (s.Length > 0 && s[0] == '+')
        {
            s = s[1..];
        }

        if (s.Length > 0 && s[^1] == '-')
        {
            if (negative)
                return AmountParseStatus.Invalid;

            negative = true;
            s = s[..^1];
        }

        var thousands = decimalSeparator == ',' ? '.' : ',';
        s = s.Replace(thousands.ToString(), string.Empty, StringComparison.Ordinal);

        if (decimalSeparator == ',')
            s = s.Replace(',', '.');

        if (s.Length == 0 || s.Count(ch => ch == '.') > 1 || s.Any(ch => ch != '.' && !char.IsAsciiDigit(ch)) || !s.Any(char.IsAsciiDigit))
            return AmountParseStatus.Invalid;

        if (!decimal.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value))
            return AmountParseStatus.TooLarge;

        if (decimal.Round(value, 2) != value)
            return AmountParseStatus.TooManyDecimals;

        if (value > MoneyRules.MaxAmount)
            return AmountParseStatus.TooLarge;

        amount = negative ? -value : value;
        return AmountParseStatus.Ok;
    }
}
