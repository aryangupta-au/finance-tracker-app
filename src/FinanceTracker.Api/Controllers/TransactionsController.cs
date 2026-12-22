using FinanceTracker.Api.Dtos;
using FinanceTracker.Application.Services;
using FinanceTracker.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/transactions")]
public sealed class TransactionsController : ControllerBase
{
    private readonly TransactionService _transactions;

    public TransactionsController(TransactionService transactions) =>
        _transactions = transactions;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Transaction>>> List(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] Guid? accountId,
        [FromQuery] Guid? categoryId,
        CancellationToken cancellationToken) =>
        Ok(await _transactions.ListAsync(from, to, accountId, categoryId, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<Transaction>> Get(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await _transactions.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<Transaction>> Create(
        CreateTransactionRequestDto request, CancellationToken cancellationToken)
    {
        var created = await _transactions.CreateAsync(
            new CreateTransactionRequest(
                request.AccountId,
                request.CategoryId,
                request.Type,
                request.AmountAud,
                request.Date,
                request.Description,
                request.Notes),
            cancellationToken: cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<Transaction>> Update(
        Guid id, UpdateTransactionRequest request, CancellationToken cancellationToken) =>
        Ok(await _transactions.UpdateAsync(
            id,
            request.AmountAud,
            request.Date,
            request.Description,
            request.Notes,
            cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await _transactions.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
