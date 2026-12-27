using System.IO.Compression;
using System.Xml.Linq;
using Raqam.Application.Exports;
using Raqam.Domain.Common;
using Raqam.Infrastructure.Exports;
using Xunit;

namespace Raqam.Api.Tests;

public class XlsxExportTests
{
    private static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";

    internal static XDocument ReadPart(ZipArchive zip, string path)
    {
        using var stream = zip.GetEntry(path)!.Open();
        return XDocument.Load(stream);
    }

    internal static XDocument Sheet(byte[] data)
    {
        using var zip = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
        return ReadPart(zip, "xl/worksheets/sheet1.xml");
    }

    internal static XElement Cell(XDocument doc, string reference) =>
        doc.Descendants(S + "c").Single(c => (string?)c.Attribute("r") == reference);

    [Fact]
    public void Package_has_only_expected_parts_and_no_external_relationships()
    {
        var bytes = XlsxExportWriter.Write(new("test", ["A"], [new object?[] { "text" }]));
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        Assert.Equal(new[] { "[Content_Types].xml", "_rels/.rels", "xl/_rels/workbook.xml.rels", "xl/styles.xml", "xl/workbook.xml", "xl/worksheets/sheet1.xml" },
            zip.Entries.Select(e => e.FullName).Order(StringComparer.Ordinal).ToArray());
        foreach (var path in zip.Entries.Select(e => e.FullName))
        {
            var xml = ReadPart(zip, path);
            Assert.DoesNotContain(xml.Descendants(), x => x.Attribute("TargetMode")?.Value == "External");
        }
        Assert.Equal("Raqam", ReadPart(zip, "xl/workbook.xml").Descendants(S + "sheet").Single().Attribute("name")?.Value);
        var sheet = ReadPart(zip, "xl/worksheets/sheet1.xml");
        Assert.Equal("A1:A2", sheet.Descendants(S + "autoFilter").Single().Attribute("ref")?.Value);
        Assert.Equal("frozen", sheet.Descendants(S + "pane").Single().Attribute("state")?.Value);
    }

    [Fact]
    public void Cells_keep_dates_money_counts_and_text_typed()
    {
        var date = new DateOnly(2026, 12, 27);
        var doc = Sheet(XlsxExportWriter.Write(new("test", ["Date", "Money", "Count", "Text", "Blank"],
            [new object?[] { date, -1234.50m, 12, "رقم, \"notes\"\nline", null }])));
        Assert.Equal("n", Cell(doc, "A2").Attribute("t")?.Value);
        Assert.Equal("3", Cell(doc, "A2").Attribute("s")?.Value);
        Assert.Equal((date.DayNumber - new DateOnly(1899, 12, 30).DayNumber).ToString(), Cell(doc, "A2").Element(S + "v")?.Value);
        Assert.Equal("2", Cell(doc, "B2").Attribute("s")?.Value);
        Assert.Equal("n", Cell(doc, "B2").Attribute("t")?.Value);
        Assert.Equal("-1234.50", Cell(doc, "B2").Element(S + "v")?.Value);
        Assert.Equal("12", Cell(doc, "C2").Element(S + "v")?.Value);
        Assert.Equal("inlineStr", Cell(doc, "D2").Attribute("t")?.Value);
        Assert.Equal("رقم, \"notes\"\nline", Cell(doc, "D2").Value);
        Assert.Empty(Cell(doc, "E2").Elements());
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+SUM(1,2)")]
    [InlineData("-2+3")]
    [InlineData("@SUM(1)")]
    [InlineData("  =HYPERLINK(\"https://example.test\")")]
    [InlineData("\u200b＝1")]
    public void Formula_like_text_is_inert_without_changing_the_value(string value)
    {
        var doc = Sheet(XlsxExportWriter.Write(new("test", ["Text"], [new object?[] { value }])));
        Assert.Equal("inlineStr", Cell(doc, "A2").Attribute("t")?.Value);
        Assert.Equal(value, Cell(doc, "A2").Value);
        Assert.Empty(doc.Descendants(S + "f"));
        Assert.Empty(doc.Descendants(S + "hyperlink"));
    }

    [Fact]
    public void Controls_escape_sequences_and_astral_unicode_are_preserved_as_spreadsheet_text()
    {
        var doc = Sheet(XlsxExportWriter.Write(new("test", ["Text"], [new object?[] { "\u0001\r\n_x000D_ 😀" }])));
        Assert.Equal("_x0001__x000D_\n_x005F_x000D_ 😀", Cell(doc, "A2").Value);
        Assert.Equal("preserve", Cell(doc, "A2").Descendants(S + "t").Single().Attribute(XNamespace.Xml + "space")?.Value);
    }

    [Fact]
    public void Very_large_decimals_and_pre_excel_dates_are_lossless_text()
    {
        var doc = Sheet(XlsxExportWriter.Write(new("test", ["Large", "Boundary", "Old", "Jan", "Mar"],
            [new object?[] { 9_999_999_999_999_999.99m, 9_999_999_999_999.99m, new DateOnly(1899, 12, 31), new DateOnly(1900, 1, 1), new DateOnly(1900, 3, 1) }])));
        Assert.Equal("inlineStr", Cell(doc, "A2").Attribute("t")?.Value);
        Assert.Equal("9999999999999999.99", Cell(doc, "A2").Value);
        Assert.Equal("n", Cell(doc, "B2").Attribute("t")?.Value);
        Assert.Equal("1899-12-31", Cell(doc, "C2").Value);
        Assert.Equal("1", Cell(doc, "D2").Value);
        Assert.Equal("61", Cell(doc, "E2").Value);
    }

    [Fact]
    public void Empty_export_has_headers_and_row_cap_rejects_oversize_exports()
    {
        var empty = Sheet(XlsxExportWriter.Write(new("test", ["Date", "Income"], [])));
        Assert.Single(empty.Descendants(S + "row"));
        Assert.Equal("A1:B1", empty.Descendants(S + "autoFilter").Single().Attribute("ref")?.Value);
        var rows = Enumerable.Repeat<object?[]>([1], 10001).ToList();
        Assert.Throws<DomainException>(() => XlsxExportWriter.Write(new("test", ["Count"], rows)));
    }

    [Theory]
    [InlineData("csv")]
    [InlineData("CSV")]
    [InlineData("xlsx")]
    [InlineData("XLSX")]
    [InlineData("pdf")]
    [InlineData("PDF")]
    public void Both_export_validators_accept_supported_formats(string format)
    {
        Assert.True(new TransactionExportQueryValidator().Validate(new TransactionExportQuery(Format: format)).IsValid);
        Assert.True(new ReportExportQueryValidator().Validate(new ReportExportQuery("cash-flow", format, new(2026, 1, 1), new(2026, 1, 31))).IsValid);
    }

    [Fact]
    public void Cancelled_export_stops_before_rendering_rows()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.Throws<OperationCanceledException>(() =>
            XlsxExportWriter.Write(new("test", ["Text"], [new object?[] { "value" }]), cts.Token));
    }
}
