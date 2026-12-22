using FinanceTracker.Api.Dtos;
using FinanceTracker.Application.Reporting;
using FinanceTracker.Application.Services;
using FinanceTracker.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/budgets")]
public sealed class BudgetsController : ControllerBase
{
    private readonly BudgetService _budgets;

    public BudgetsController(BudgetService budgets) => _budgets = budgets;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Budget>>> List(
        CancellationToken cancellationToken) =>
        Ok(await _budgets.ListAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<Budget>> Create(
        CreateBudgetRequest request, CancellationToken cancellationToken)
    {
        var created = await _budgets.CreateAsync(
            request.CategoryId,
            request.LimitAud,
            request.Period,
            request.StartDate,
            cancellationToken);
        return Created($"/api/budgets/{created.Id}", created);
    }

    /// <summary>How every budget is tracking in its current window.</summary>
    [HttpGet("progress")]
    public async Task<ActionResult<IReadOnlyList<BudgetProgress>>> Progress(
        [FromQuery] DateOnly? onDate, CancellationToken cancellationToken) =>
        Ok(await _budgets.ProgressAsync(
            onDate ?? DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken));

    /// <summary>Budgets at/above 80% (warning) or over their limit.</summary>
    [HttpGet("alerts")]
    public async Task<ActionResult<IReadOnlyList<BudgetAlert>>> Alerts(
        [FromQuery] DateOnly? onDate, CancellationToken cancellationToken) =>
        Ok(await _budgets.AlertsAsync(
            onDate ?? DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await _budgets.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
