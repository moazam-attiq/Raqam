using Raqam.Domain.Imports;
using Xunit;

namespace Raqam.Domain.Tests;

public class DateFormatsTests
{
    [Theory]
    [InlineData("d/M/yyyy", "31/12/2026", 2026, 12, 31)]
    [InlineData("d/M/yyyy", "5/1/2026", 2026, 1, 5)]
    [InlineData("d/M/yyyy", "05/01/2026", 2026, 1, 5)]
    [InlineData("d-M-yyyy", "31-12-2026", 2026, 12, 31)]
    [InlineData("d.M.yyyy", "31.12.2026", 2026, 12, 31)]
    [InlineData("yyyy-M-d", "2026-12-31", 2026, 12, 31)]
    [InlineData("yyyy/M/d", "2026/01/05", 2026, 1, 5)]
    [InlineData("M/d/yyyy", "12/31/2026", 2026, 12, 31)]
    [InlineData("d MMM yyyy", "31 Dec 2026", 2026, 12, 31)]
    [InlineData("d-MMM-yyyy", "05-Jan-2026", 2026, 1, 5)]
    [InlineData("d MMMM yyyy", "31 December 2026", 2026, 12, 31)]
    public void Each_layout_parses_its_own_dates(string format, string text, int year, int month, int day)
    {
        Assert.True(DateFormats.TryParse(text, format, out var date));
        Assert.Equal(new DateOnly(year, month, day), date);
    }

    [Theory]
    [InlineData("d/M/yyyy", "12/31/2026")] // month 31 does not exist
    [InlineData("d/M/yyyy", "31/02/2026")]
    [InlineData("d/M/yyyy", "2026-12-31")]
    [InlineData("d/M/yyyy", "")]
    [InlineData("d/M/yyyy", "   ")]
    [InlineData("d/M/yyyy", "tomorrow")]
    public void Dates_outside_the_layout_are_refused(string format, string text)
    {
        Assert.False(DateFormats.TryParse(text, format, out _));
    }

    [Fact]
    public void Surrounding_spaces_are_ignored()
    {
        Assert.True(DateFormats.TryParse(" 31/12/2026 ", "d/M/yyyy", out var date));
        Assert.Equal(new DateOnly(2026, 12, 31), date);
    }

    [Fact]
    public void Candidates_names_the_one_layout_that_fits_every_sample()
    {
        var candidates = DateFormats.Candidates(["31/12/2026", "05/01/2026", null, ""]);

        Assert.Equal(new[] { "d/M/yyyy" }, candidates);
    }

    [Fact]
    public void Candidates_reports_ambiguity_when_day_and_month_could_swap()
    {
        var candidates = DateFormats.Candidates(["05/01/2026", "03/02/2026"]);

        Assert.Equal(new[] { "d/M/yyyy", "M/d/yyyy" }, candidates);
    }

    [Fact]
    public void Candidates_is_empty_when_nothing_fits_or_there_are_no_samples()
    {
        Assert.Empty(DateFormats.Candidates(["not a date"]));
        Assert.Empty(DateFormats.Candidates([null, " "]));
    }

    [Fact]
    public void Only_listed_layouts_are_supported()
    {
        Assert.True(DateFormats.IsSupported("d/M/yyyy"));
        Assert.False(DateFormats.IsSupported("dd/MM/yy"));
        Assert.False(DateFormats.IsSupported(null));
    }
}
