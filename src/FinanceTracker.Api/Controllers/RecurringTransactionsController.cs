using FinanceTracker.Api.Dtos;
using FinanceTracker.Application.Services;
using FinanceTracker.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/recurring-transactions")]
public sealed class RecurringTransactionsController : ControllerBase
{
    private readonly RecurringTransactionService _recurring;

    public RecurringTransactionsController(RecurringTransactionService recurring) =>
        _recurring = recurring;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RecurringTransaction>>> List(
        CancellationToken cancellationToken) =>
        Ok(await _recurring.ListAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<RecurringTransaction>> Create(
        CreateRecurringTransactionRequestDto request, CancellationToken cancellationToken)
    {
        var created = await _recurring.CreateAsync(
            new CreateRecurringTransactionRequest(
                request.AccountId,
                request.CategoryId,
                request.Type,
                request.AmountAud,
                request.Description,
                request.Frequency,
                request.NextDueDate,
                request.EndDate),
            cancellationToken);
        return Created($"/api/recurring-transactions/{created.Id}", created);
    }

    /// <summary>
    /// Materialises every occurrence due up to today (or
    /// <paramref name="upToDate"/>) into real transactions.
    /// </summary>
    [HttpPost("generate-due")]
    public async Task<ActionResult<IReadOnlyList<Transaction>>> GenerateDue(
        [FromQuery] DateOnly? upToDate, CancellationToken cancellationToken) =>
        Ok(await _recurring.GenerateDueTransactionsAsync(
            upToDate ?? DateOnly.FromDateTime(DateTime.UtcNow), cancellationToken));

    [HttpPost("{id:guid}/deactivate")]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await _recurring.DeactivateAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await _recurring.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
