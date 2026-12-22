using FinanceTracker.Api.Dtos;
using FinanceTracker.Application.Services;
using FinanceTracker.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/savings-goals")]
public sealed class SavingsGoalsController : ControllerBase
{
    private readonly SavingsGoalService _goals;

    public SavingsGoalsController(SavingsGoalService goals) => _goals = goals;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SavingsGoal>>> List(
        CancellationToken cancellationToken) =>
        Ok(await _goals.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SavingsGoal>> Get(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await _goals.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<SavingsGoal>> Create(
        CreateSavingsGoalRequest request, CancellationToken cancellationToken)
    {
        var created = await _goals.CreateAsync(
            request.Name,
            request.TargetAmountAud,
            request.SavedAmountAud,
            request.TargetDate,
            cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPost("{id:guid}/contribute")]
    public async Task<ActionResult<SavingsGoal>> Contribute(
        Guid id, GoalAmountRequest request, CancellationToken cancellationToken) =>
        Ok(await _goals.ContributeAsync(id, request.AmountAud, cancellationToken));

    [HttpPost("{id:guid}/withdraw")]
    public async Task<ActionResult<SavingsGoal>> Withdraw(
        Guid id, GoalAmountRequest request, CancellationToken cancellationToken) =>
        Ok(await _goals.WithdrawAsync(id, request.AmountAud, cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await _goals.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
