using System.Text;
using Raqam.Application.Exports;
using Raqam.Application.Reports;
using Raqam.Domain.Transactions;
using Raqam.Infrastructure.Exports;
using Xunit;

namespace Raqam.Api.Tests;

/// <summary>Pure calculation and file-format tests, no database or listener.</summary>
public class ReportAndCsvModelTests
{
    [Fact]
    public void Weekly_periods_clip_to_inclusive_range_and_include_empty_weeks()
    {
        var query = new ReportQuery(new(2026, 12, 3), new(2026, 12, 16), Grouping: ReportGrouping.Weekly);
        var report = ReportPeriods.Build(query, [
            new(new(2026, 12, 3), TransactionType.Income, 100.25m, 1),
            new(new(2026, 12, 3), TransactionType.DebtBorrowed, 200m, 1),
            new(new(2026, 12, 16), TransactionType.Expense, 20.01m, 1),
        ]);
        Assert.Equal(3, report.Periods.Count);
        Assert.Equal(new DateOnly(2026, 12, 3), report.Periods[0].From);
        Assert.Equal(new DateOnly(2026, 12, 6), report.Periods[0].To);
        Assert.Equal(0m, report.Periods[1].Totals.Net);
        Assert.Equal(new DateOnly(2026, 12, 16), report.Periods[2].To);
        Assert.Equal(80.24m, report.Totals.Net);
        Assert.Equal(200m, report.Totals.DebtBorrowed);
        Assert.Equal(2, report.Totals.IncomeExpenseCount);
        Assert.Equal(3, report.Totals.LedgerEntryCount);
        Assert.Equal(report.Totals.Net, report.Periods.Sum(p => p.Totals.Net));
    }

    [Theory]
    [InlineData(ReportGrouping.Daily, 3)]
    [InlineData(ReportGrouping.Weekly, 1)]
    [InlineData(ReportGrouping.Monthly, 2)]
    [InlineData(ReportGrouping.Yearly, 2)]
    public void Empty_periods_cross_year_without_losing_days(ReportGrouping grouping, int expected)
    {
        var from = new DateOnly(2025, 12, 30);
        var to = new DateOnly(2026, 1, 1);
        var report = ReportPeriods.Build(new(from, to, Grouping: grouping), []);
        Assert.Equal(expected, report.Periods.Count);
        Assert.Equal(from, report.Periods[0].From);
        Assert.Equal(to, report.Periods[^1].To);
        Assert.Equal(3, report.Periods.Sum(p => p.To.DayNumber - p.From.DayNumber + 1));
        Assert.All(report.Periods, p => Assert.Equal(0m, p.Totals.Net));
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+SUM(1,2)")]
    [InlineData("-1+2")]
    [InlineData("@SUM(1)")]
    [InlineData("  =HYPERLINK(\"https://example.test\")")]
    [InlineData("\tHello")]
    [InlineData("\r=1")]
    [InlineData("\n@SUM(1)")]
    [InlineData("\u200b＝1")]
    public void Formula_like_text_is_neutralized_and_csv_quotes_are_escaped(string value)
    {
        var bytes = CsvExportWriter.Write(new("test", ["Text", "Amount (PKR)"], [new object?[] { value, -10.25m }]));
        Assert.Equal(new byte[] { 0xef, 0xbb, 0xbf }, bytes[..3]);
        var csv = Encoding.UTF8.GetString(bytes[3..]);
        Assert.Equal("\"Text\",\"Amount (PKR)\"\r\n\"'" + value.Replace("\"", "\"\"") + "\",-10.25\r\n", csv);
    }

    [Fact]
    public void Csv_preserves_unicode_commas_quotes_newlines_dates_and_numbers()
    {
        var bytes = CsvExportWriter.Write(new("test", ["Date", "Text", "PKR", "Count", "Empty"],
            [new object?[] { new DateOnly(2026, 12, 27), "رقم, \"notes\"\nline", 1234.50m, 2, null }]));
        var csv = Encoding.UTF8.GetString(bytes[3..]);
        Assert.Equal("\"Date\",\"Text\",\"PKR\",\"Count\",\"Empty\"\r\n\"2026-12-27\",\"رقم, \"\"notes\"\"\nline\",1234.50,2,\"\"\r\n", csv);
    }

    [Fact]
    public void Invalid_export_queries_are_rejected()
    {
        Assert.False(new TransactionExportQueryValidator().Validate(new TransactionExportQuery(Format: "zip")).IsValid);
        Assert.False(new ReportExportQueryValidator().Validate(new ReportExportQuery("cash-flow")).IsValid);
        Assert.False(new ReportExportQueryValidator().Validate(new ReportExportQuery("unknown", From: new(2026, 1, 1), To: new(2026, 1, 2))).IsValid);
        Assert.False(new ReportExportQueryValidator().Validate(new ReportExportQuery("budget-performance", AccountId: Guid.NewGuid(), Year: 2026, Month: 1)).IsValid);
        Assert.True(new ReportExportQueryValidator().Validate(new ReportExportQuery("budget-performance", Year: 2026, Month: 1)).IsValid);
        Assert.True(new ReportExportQueryValidator().Validate(new ReportExportQuery("monthly-summary", From: new(2026, 1, 1), To: new(2026, 1, 2))).IsValid);
    }
}
