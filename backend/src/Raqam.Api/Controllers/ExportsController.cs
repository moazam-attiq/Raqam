using Microsoft.AspNetCore.Mvc;
using Raqam.Application.Exports;
using Raqam.Infrastructure.Exports;

namespace Raqam.Api.Controllers;

[ApiController]
[Route("api/v1/exports")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ExportsController(ExportService exports) : ControllerBase
{
    [HttpGet("transactions")]
    public async Task<IActionResult> Transactions([FromQuery] TransactionExportQuery query, CancellationToken ct) =>
        Download(await exports.TransactionsAsync(query, ct), query.Format, DateRange(query.From, query.To), ct);

    [HttpGet("report")]
    public async Task<IActionResult> Report([FromQuery] ReportExportQuery query, CancellationToken ct) =>
        Download(await exports.ReportAsync(query, ct), query.Format, query.IsBudget ? FormattableString.Invariant($"{query.Year:0000}-{query.Month:00}") : DateRange(query.From, query.To), ct);

    private FileContentResult Download(ExportTable table, string format, string? scope, CancellationToken ct) => format.ToLowerInvariant() switch
    {
        "csv" => File(CsvExportWriter.Write(table), "text/csv; charset=utf-8", table.FileName + ".csv"),
        "xlsx" => File(XlsxExportWriter.Write(table, ct), XlsxExportWriter.ContentType, table.FileName + ".xlsx"),
        "pdf" => File(PdfExportWriter.Write(table, scope, ct), PdfExportWriter.ContentType, table.FileName + ".pdf"),
        _ => throw new InvalidOperationException("Unsupported export format."),
    };

    private static string? DateRange(DateOnly? from, DateOnly? to) => (from, to) switch
    {
        (not null, not null) => FormattableString.Invariant($"{from:yyyy-MM-dd} to {to:yyyy-MM-dd}"),
        (not null, null) => FormattableString.Invariant($"From {from:yyyy-MM-dd}"),
        (null, not null) => FormattableString.Invariant($"Through {to:yyyy-MM-dd}"),
        _ => null,
    };
}
