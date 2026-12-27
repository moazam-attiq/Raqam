using System.Globalization;
using System.Text;
using QuestPDF.Drawing;
using QuestPDF.Drawing.Exceptions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Raqam.Application.Exports;
using Raqam.Domain.Common;

namespace Raqam.Infrastructure.Exports;

/// <summary>
/// Printable, paginated ledger tables from the same typed data as the spreadsheet exports.
/// No markup, links, scripts, or user-provided resource URLs are interpreted.
/// </summary>
public static class PdfExportWriter
{
    public const string ContentType = "application/pdf";
    public const int MaxRows = 1000;
    private const string Navy = "#234F75";
    private const string Muted = "#516170";

    // The project owner confirmed Community License eligibility (D075). Register the embedded
    // fallback only once, on first PDF use, so startup and non-PDF endpoints do not need native rendering.
    private static readonly Lazy<bool> FontRegistration = new(() =>
    {
        QuestPDF.Settings.License = LicenseType.Community;
        QuestPDF.Settings.ThrowOnMissingTextGlyphs = true;
        using var font = typeof(PdfExportWriter).Assembly.GetManifestResourceStream("Raqam.Exports.NotoNaskhArabic-Regular.ttf")
            ?? throw new InvalidOperationException("PDF font is missing.");
        FontManager.RegisterFontFromStream(font);
        return true;
    });

    public static byte[] Write(ExportTable table, string? scope = null, CancellationToken ct = default)
    {
        // A large spreadsheet remains useful; a 1,000+ row PDF is not. Fail before layout,
        // rather than silently truncating or generating an unbounded number of pages.
        if (table.Rows.Count > MaxRows)
            throw new DomainException($"PDF export contains more than {MaxRows} rows. Narrow the filters or choose CSV or Excel.");
        if (table.Headings.Count is < 1 or > 12 || table.Rows.Any(row => row.Length != table.Headings.Count))
            throw new InvalidOperationException("Invalid export table shape.");
        ct.ThrowIfCancellationRequested();
        _ = FontRegistration.Value;

        try
        {
            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    // The 12-column cash-flow table needs A3 landscape; the other tables fit A4 landscape.
                    page.Size(table.Headings.Count > 9 ? PageSizes.A3.Landscape() : PageSizes.A4.Landscape());
                    page.Margin(28);
                    page.DefaultTextStyle(style => style.FontFamily("Lato", "Noto Naskh Arabic").FontSize(9).FontColor("#182B3A"));
                    page.Header().Column(column =>
                    {
                        column.Item().Text("Raqam").FontSize(12).SemiBold().FontColor(Navy);
                        column.Item().PaddingTop(4).Text(Title(table.FileName)).FontSize(20).Bold();
                        column.Item().PaddingTop(3).Text(
                            string.Join("  |  ", new[] { scope, $"{table.Rows.Count.ToString(CultureInfo.InvariantCulture)} rows", "Amounts in PKR" }
                                .Where(value => !string.IsNullOrWhiteSpace(value))))
                            .FontColor(Muted);
                    });
                    page.Content().PaddingVertical(12).Column(column =>
                    {
                        if (table.Rows.Count == 0)
                            column.Item().PaddingBottom(8).Text("No matching records.").FontColor(Muted);
                        column.Item().Table(grid =>
                        {
                            grid.ColumnsDefinition(columns =>
                            {
                                foreach (var heading in table.Headings)
                                    columns.RelativeColumn(Width(heading));
                            });
                            grid.Header(header =>
                            {
                                foreach (var heading in table.Headings)
                                    header.Cell().Background(Navy).Padding(5).Text(heading).FontColor("#FFFFFF").SemiBold();
                            });
                            for (var i = 0; i < table.Rows.Count; i++)
                            {
                                ct.ThrowIfCancellationRequested();
                                foreach (var cell in table.Rows[i])
                                {
                                    var target = grid.Cell()
                                        .Background(i % 2 == 0 ? "#FFFFFF" : "#F2F5F8")
                                        .BorderBottom(0.5f).BorderColor("#DCE3E8").Padding(5);
                                    if (cell is decimal or int)
                                        target.AlignRight().Text(CellText(cell));
                                    else
                                        target.Text(CellText(cell));
                                }
                            }
                        });
                    });
                    page.Footer().AlignRight().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });
            return document.GeneratePdf();
        }
        catch (DocumentLayoutException)
        {
            throw new DomainException("The PDF could not fit the report on a page. Narrow the filters or choose CSV or Excel.");
        }
        catch (DocumentDrawingException)
        {
            // Do not log user text in an exception or send an incomplete financial PDF.
            // Other scripts/symbols may require another licensed fallback font.
            throw new DomainException("The PDF could not render all text. Choose CSV or Excel to preserve the exact values.");
        }
    }

    private static string Title(string filename) => filename switch
    {
        "raqam-account-history" => "Account history",
        "raqam-transactions" => "Transactions",
        "raqam-cash-flow" => "Cash flow",
        "raqam-monthly-summary" => "Monthly summary",
        "raqam-savings-trend" => "Savings trend",
        "raqam-category-breakdown" => "Category breakdown",
        "raqam-account-breakdown" => "Account breakdown",
        "raqam-budget-performance" => "Budget performance",
        _ => "Financial report",
    };

    private static float Width(string heading) => heading switch
    {
        "Description" => 2.8f,
        "Merchant" or "Category" or "Source account" or "Destination account" or "Account" => 1.6f,
        "Date" or "From" or "To" => 1.15f,
        "Year" or "Month" => 0.7f,
        _ => heading.Contains("(PKR)", StringComparison.Ordinal) ? 1.25f : 1f,
    };

    private static string CellText(object? cell) => cell switch
    {
        null => "",
        string value => Printable(value),
        DateOnly value => value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        decimal value => value.ToString("#,0.00", CultureInfo.InvariantCulture),
        int value => value.ToString(CultureInfo.InvariantCulture),
        _ => throw new InvalidOperationException("Unsupported export cell type."),
    };

    // Normalize only display controls; ordinary Unicode, formula-like text and newlines remain text.
    private static string Printable(string value)
    {
        var result = new StringBuilder(value.Length);
        foreach (var character in value.Replace("\r\n", "\n").Replace('\r', '\n'))
        {
            if (character == '\t') result.Append("    ");
            else if (character != '\n' && char.IsControl(character))
                result.Append("\\u").Append(((int)character).ToString("X4", CultureInfo.InvariantCulture));
            else result.Append(character);
        }
        return result.ToString();
    }
}
