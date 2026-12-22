using FinanceTracker.Api.Dtos;
using FinanceTracker.Application.Services;
using FinanceTracker.Domain.Models;
using Microsoft.AspNetCore.Mvc;

namespace FinanceTracker.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly CategoryService _categories;

    public CategoriesController(CategoryService categories) => _categories = categories;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Category>>> List(
        CancellationToken cancellationToken) =>
        Ok(await _categories.ListAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<Category>> Create(
        CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var created = await _categories.CreateAsync(
            request.Name, request.Type, request.ColourHex, cancellationToken);
        return Created($"/api/categories/{created.Id}", created);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await _categories.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
