using Microsoft.AspNetCore.Mvc;
using Raqam.Application.SavingsGoals;

namespace Raqam.Api.Controllers;

[ApiController]
[Route("api/v1/savings-goals")]
public class SavingsGoalsController(SavingsGoalService savings) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SavingsGoalResponse>>> List(
        [FromQuery] bool includeArchived, CancellationToken cancellationToken) =>
        Ok(await savings.ListAsync(includeArchived, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SavingsGoalResponse>> Get(Guid id, CancellationToken cancellationToken) =>
        Ok(await savings.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<SavingsGoalResponse>> Create(CreateSavingsGoalRequest request, CancellationToken cancellationToken)
    {
        var goal = await savings.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = goal.Id }, goal);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<SavingsGoalResponse>> Update(Guid id, UpdateSavingsGoalRequest request, CancellationToken cancellationToken) =>
        Ok(await savings.UpdateAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/archive")]
    public async Task<ActionResult<SavingsGoalResponse>> Archive(Guid id, ArchiveSavingsGoalRequest request, CancellationToken cancellationToken) =>
        Ok(await savings.ArchiveAsync(id, request, cancellationToken));

    [HttpGet("{id:guid}/contributions")]
    public async Task<ActionResult<IReadOnlyList<SavingsContributionResponse>>> History(Guid id, CancellationToken cancellationToken) =>
        Ok(await savings.HistoryAsync(id, cancellationToken));

    [HttpPost("{id:guid}/contributions")]
    public async Task<ActionResult<SavingsHistoryResult>> AddContribution(Guid id,
        AddSavingsContributionRequest request, CancellationToken cancellationToken) =>
        Ok(await savings.AddContributionAsync(id, request, cancellationToken));

    [HttpPost("{id:guid}/contributions/{contributionId:guid}/reverse")]
    public async Task<ActionResult<SavingsHistoryResult>> ReverseContribution(Guid id, Guid contributionId,
        ReverseSavingsContributionRequest request, CancellationToken cancellationToken) =>
        Ok(await savings.ReverseContributionAsync(id, contributionId, request, cancellationToken));
}
