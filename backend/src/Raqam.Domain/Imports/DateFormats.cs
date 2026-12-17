using System.Globalization;

namespace Raqam.Domain.Imports;

/// <summary>One date layout a statement can use, with the label the person sees when choosing it.</summary>
public sealed record DateFormatOption(string Format, string Label);

/// <summary>
/// The date layouts an import understands (D057). Each is parsed exactly, never guessed per row, so a
/// row that does not match the chosen layout is reported rather than read as a different date.
/// Single-letter day and month accept 5 and 05 alike. The day-first layouts come first because they
/// are the usual ones in Pakistan; a statement whose dates fit both day-first and month-first is
/// reported as ambiguous so the person chooses.
/// </summary>
public static class DateFormats
{
    public static readonly IReadOnlyList<DateFormatOption> Supported =
    [
        new("d/M/yyyy", "Day/month/year, 31/12/2026"),
        new("d-M-yyyy", "Day-month-year, 31-12-2026"),
        new("d.M.yyyy", "Day.month.year, 31.12.2026"),
        new("yyyy-M-d", "Year-month-day, 2026-12-31"),
        new("yyyy/M/d", "Year/month/day, 2026/12/31"),
        new("M/d/yyyy", "Month/day/year, 12/31/2026"),
        new("d MMM yyyy", "Day month-name year, 31 Dec 2026"),
        new("d-MMM-yyyy", "Day-month-name-year, 31-Dec-2026"),
        new("d MMMM yyyy", "Day full-month-name year, 31 December 2026"),
    ];

    public static bool IsSupported(string? format) =>
        format is not null && Supported.Any(option => option.Format == format);

    public static bool TryParse(string? text, string format, out DateOnly date)
    {
        date = default;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        return DateOnly.TryParseExact(text.Trim(), format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    public static string Label(string format) =>
        Supported.FirstOrDefault(option => option.Format == format)?.Label ?? format;

    /// <summary>
    /// The layouts under which every non-blank sample parses, in the order of <see cref="Supported"/>.
    /// None means the sample fits no known layout; more than one means the dates are ambiguous.
    /// </summary>
    public static IReadOnlyList<string> Candidates(IEnumerable<string?> samples)
    {
        var values = samples.Where(sample => !string.IsNullOrWhiteSpace(sample)).ToList();

        if (values.Count == 0)
            return [];

        return Supported
            .Where(option => values.All(value => TryParse(value, option.Format, out _)))
            .Select(option => option.Format)
            .ToList();
    }
}
