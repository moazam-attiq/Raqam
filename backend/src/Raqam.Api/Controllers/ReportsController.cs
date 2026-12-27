using Microsoft.AspNetCore.Mvc;
using Raqam.Application.Reports;

namespace Raqam.Api.Controllers;

[ApiController]
[Route("api/v1/reports")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class ReportsController(ReportService reports) : ControllerBase
{
    [HttpGet("cash-flow")]
    public async Task<ActionResult<CashFlowReport>> CashFlow([FromQuery] ReportQuery query, CancellationToken ct) =>
        Ok(await reports.CashFlowAsync(query, ct));

    [HttpGet("monthly-summary")]
    [HttpGet("savings-trend")]
    public async Task<ActionResult<CashFlowReport>> Monthly([FromQuery] ReportQuery query, CancellationToken ct) =>
        Ok(await reports.CashFlowAsync(query with { Grouping = ReportGrouping.Monthly }, ct));

    [HttpGet("category-breakdown")]
    public async Task<ActionResult<BreakdownReport>> Categories([FromQuery] ReportQuery query, CancellationToken ct) =>
        Ok(await reports.CategoriesAsync(query, ct));

    [HttpGet("account-breakdown")]
    public async Task<ActionResult<BreakdownReport>> Accounts([FromQuery] ReportQuery query, CancellationToken ct) =>
        Ok(await reports.AccountsAsync(query, ct));

    [HttpGet("budget-performance")]
    public async Task<ActionResult<IReadOnlyList<BudgetReportRow>>> Budgets([FromQuery] BudgetReportQuery query, CancellationToken ct) =>
        Ok(await reports.BudgetPerformanceAsync(query, ct));
}
