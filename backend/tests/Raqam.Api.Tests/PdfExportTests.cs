using System.Text;
using Raqam.Application.Exports;
using Raqam.Domain.Common;
using Raqam.Infrastructure.Exports;
using Xunit;

namespace Raqam.Api.Tests;

public class PdfExportTests
{
    internal static void AssertPdf(byte[] bytes)
    {
        Assert.True(bytes.Length > 100);
        Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(bytes[..8]));
        Assert.EndsWith("%%EOF", Encoding.ASCII.GetString(bytes[^Math.Min(bytes.Length, 64)..]).TrimEnd());
    }

    [Fact]
    public void Pdf_renders_text_dates_and_amounts_with_arabic_urdu_fallback()
    {
        var data = new ExportTable("raqam-transactions", ["Date", "Description", "Amount (PKR)", "Count"],
            [new object?[] { new DateOnly(2026, 12, 27), "رقم، کھانا =1+1\r\nline\t2", -1234.50m, 5 }]);
        AssertPdf(PdfExportWriter.Write(data, "December 2026"));
    }

    [Fact]
    public void Pdf_renders_header_only_report()
    {
        AssertPdf(PdfExportWriter.Write(new("raqam-budget-performance", ["Year", "Month", "Category"], []), "2026-12"));
    }

    [Fact]
    public void Pdf_renders_large_wide_report_with_many_rows()
    {
        string[] headings = ["From", "To", "Income (PKR)", "Expense (PKR)", "Net (PKR)", "Transfers (PKR)", "Money lent (PKR)",
            "Money borrowed (PKR)", "Repayments received (PKR)", "Repayments paid (PKR)", "Income/expense count", "Ledger entry count"];
        var rows = Enumerable.Range(0, 150).Select(i => new object?[] { new DateOnly(2026, 1, 1).AddDays(i),
            new DateOnly(2026, 1, 1).AddDays(i), 1234.50m, 200m, 1034.50m, 10m, 5m, 100m, 5m, 2m, 1, 3 }).ToList();
        AssertPdf(PdfExportWriter.Write(new("raqam-cash-flow", headings, rows)));
    }

    [Fact]
    public void Pdf_rejects_oversized_export_before_rendering_and_respects_cancellation()
    {
        var rows = Enumerable.Repeat<object?[]>(new object?[] { 1 }, PdfExportWriter.MaxRows + 1).ToList();
        Assert.Throws<DomainException>(() => PdfExportWriter.Write(new("test", ["Count"], rows)));
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.Throws<OperationCanceledException>(() => PdfExportWriter.Write(new("test", ["Count"], []), ct: cts.Token));
    }
}
