using Microsoft.AspNetCore.Mvc;
using Raqam.Application.RecurringTransactions;

namespace Raqam.Api.Controllers;

/// <summary>Owner-scoped schedule management and explicit review of due occurrences (D062–D064).</summary>
[ApiController]
[Route("api/v1/recurring-transactions")]
public class RecurringTransactionsController(RecurringTransactionService recurring) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecurringTransactionResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await recurring.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RecurringTransactionResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await recurring.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<RecurringTransactionResponse>> Create(
        CreateRecurringTransactionRequest request, CancellationToken cancellationToken)
    {
        var schedule = await recurring.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = schedule.Id }, schedule);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<RecurringTransactionResponse>> Update(
        Guid id, UpdateRecurringTransactionRequest request, CancellationToken cancellationToken) =>
        Ok(await recurring.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/pause")]
    public async Task<ActionResult<RecurringTransactionResponse>> Pause(
        Guid id, RecurringLifecycleRequest request, CancellationToken cancellationToken) =>
        Ok(await recurring.PauseAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/resume")]
    public async Task<ActionResult<RecurringTransactionResponse>> Resume(
        Guid id, RecurringLifecycleRequest request, CancellationToken cancellationToken) =>
        Ok(await recurring.ResumeAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/cancel")]
    public async Task<ActionResult<RecurringTransactionResponse>> Cancel(
        Guid id, RecurringLifecycleRequest request, CancellationToken cancellationToken) =>
        Ok(await recurring.CancelAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/generate")]
    public async Task<ActionResult<RecurringOccurrenceResult>> Generate(
        Guid id, ResolveRecurringOccurrenceRequest request, CancellationToken cancellationToken) =>
        Ok(await recurring.GenerateAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/skip")]
    public async Task<ActionResult<RecurringOccurrenceResult>> Skip(
        Guid id, ResolveRecurringOccurrenceRequest request, CancellationToken cancellationToken) =>
        Ok(await recurring.SkipAsync(id, request, cancellationToken));
}
