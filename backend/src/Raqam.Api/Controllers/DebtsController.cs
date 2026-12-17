using Microsoft.AspNetCore.Mvc;
using Raqam.Application.Debts;

namespace Raqam.Api.Controllers;

[ApiController]
[Route("api/v1/debts")]
public class DebtsController(DebtService debts) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DebtResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await debts.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DebtResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await debts.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<DebtResponse>> Create(CreateDebtRequest request, CancellationToken cancellationToken)
    {
        var debt = await debts.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = debt.Id }, debt);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<DebtResponse>> Update(Guid id, UpdateDebtRequest request, CancellationToken cancellationToken) =>
        Ok(await debts.UpdateAsync(id, request, cancellationToken));

    [HttpGet("{id:guid}/repayments")]
    public async Task<ActionResult<IReadOnlyList<DebtRepaymentResponse>>> History(Guid id, CancellationToken cancellationToken) =>
        Ok(await debts.HistoryAsync(id, cancellationToken));

    [HttpPost("{id:guid}/repayments")]
    public async Task<ActionResult<DebtRepaymentResult>> AddRepayment(Guid id, AddDebtRepaymentRequest request, CancellationToken cancellationToken) =>
        Ok(await debts.AddRepaymentAsync(id, request, cancellationToken));
}
