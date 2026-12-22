using FinanceTracker.Api.Dtos;
using FinanceTracker.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/accounts")]
public sealed class AccountsController : ControllerBase
{
    private readonly AccountService _accounts;

    public AccountsController(AccountService accounts) => _accounts = accounts;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AccountSummary>>> List(
        CancellationToken cancellationToken) =>
        Ok(await _accounts.ListAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AccountSummary>> Get(
        Guid id, CancellationToken cancellationToken) =>
        Ok(await _accounts.GetAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<AccountSummary>> Create(
        CreateAccountRequest request, CancellationToken cancellationToken)
    {
        var created = await _accounts.CreateAsync(
            request.Name, request.Type, request.OpeningBalanceAud, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}/name")]
    public async Task<ActionResult<AccountSummary>> Rename(
        Guid id, RenameAccountRequest request, CancellationToken cancellationToken) =>
        Ok(await _accounts.RenameAsync(id, request.Name, cancellationToken));

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        await _accounts.ArchiveAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await _accounts.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
