using FinanceTracker.Application.Abstractions;
using FinanceTracker.Application.Validation;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Application.Services;

public sealed class CategoryService
{
    private readonly ICategoryRepository _categories;

    public CategoryService(ICategoryRepository categories) => _categories = categories;

    public Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default) =>
        _categories.ListAsync(cancellationToken);

    public async Task<Category> CreateAsync(
        string name,
        TransactionType type,
        string? colourHex,
        CancellationToken cancellationToken = default)
    {
        new RequestValidator()
            .Required(name, "name")
            .MaxLength(name, "name", 60)
            .ThrowIfInvalid();

        var existing = await _categories.ListAsync(cancellationToken);
        if (existing.Any(c => c.Type == type
                              && string.Equals(c.Name, name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["name"] = new[] { $"A {type} category named '{name.Trim()}' already exists." }
            });
        }

        Category category;
        try
        {
            category = new Category(Guid.NewGuid(), name, type, colourHex);
        }
        catch (ArgumentException ex)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["colourHex"] = new[] { ex.Message }
            });
        }

        await _categories.AddAsync(category, cancellationToken);
        return category;
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _categories.DeleteAsync(id, cancellationToken);
}
