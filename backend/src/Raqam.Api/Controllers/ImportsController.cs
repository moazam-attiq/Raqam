using Microsoft.AspNetCore.Mvc;
using Raqam.Application.Common;
using Raqam.Application.Imports;
using Raqam.Domain.Imports;

namespace Raqam.Api.Controllers;

[ApiController]
[Route("api/v1/imports")]
public class ImportsController(ImportService imports) : ControllerBase
{
    /// <summary>A little above the file limit, to leave room for the multipart form around the file.</summary>
    private const int MaxUploadBytes = CsvReader.MaxBytes + 64 * 1024;

    /// <summary>The supported date layouts and the upload limits (D057).</summary>
    [HttpGet("options")]
    public ActionResult<ImportOptionsResponse> Options() => Ok(ImportService.Options());

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ImportBatchSummary>>> List(CancellationToken cancellationToken) =>
        Ok(await imports.ListAsync(cancellationToken));

    /// <summary>Multipart form with <c>accountId</c> and <c>file</c>. The content is checked by the Domain reader.</summary>
    [HttpPost]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public async Task<ActionResult<ImportBatchResponse>> Upload(
        [FromForm] Guid accountId, IFormFile file, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        await file.CopyToAsync(content, cancellationToken);

        var batch = await imports.UploadAsync(
            new ImportUpload(accountId, file.FileName, content.ToArray()), cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = batch.Id }, batch);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ImportBatchResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await imports.GetAsync(id, cancellationToken));

    /// <summary>Filters: status, needsCategory; plus page and pageSize.</summary>
    [HttpGet("{id:guid}/rows")]
    public async Task<ActionResult<PagedResult<ImportRowResponse>>> Rows(
        Guid id, [FromQuery] ImportRowQuery query, CancellationToken cancellationToken) =>
        Ok(await imports.ListRowsAsync(id, query, cancellationToken));

    [HttpPut("{id:guid}/mapping")]
    public async Task<ActionResult<ImportBatchResponse>> ApplyMapping(
        Guid id, ImportMapping mapping, CancellationToken cancellationToken) =>
        Ok(await imports.ApplyMappingAsync(id, mapping, cancellationToken));

    /// <summary>Includes, excludes or categorises the chosen rows and answers with the new totals (D059).</summary>
    [HttpPatch("{id:guid}/rows")]
    public async Task<ActionResult<ImportRowCounts>> UpdateRows(
        Guid id, UpdateImportRowsRequest request, CancellationToken cancellationToken) =>
        Ok(await imports.UpdateRowsAsync(id, request, cancellationToken));

    /// <summary>Safe to repeat: a confirmed batch is returned unchanged (D060).</summary>
    [HttpPost("{id:guid}/confirm")]
    public async Task<ActionResult<ImportBatchResponse>> Confirm(Guid id, CancellationToken cancellationToken) =>
        Ok(await imports.ConfirmAsync(id, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<ImportBatchResponse>> Cancel(Guid id, CancellationToken cancellationToken) =>
        Ok(await imports.CancelAsync(id, cancellationToken));
}
