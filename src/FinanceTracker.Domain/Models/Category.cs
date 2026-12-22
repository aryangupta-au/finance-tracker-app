using FinanceTracker.Domain.Common;
using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Domain.Models;

/// <summary>A user-facing grouping for income or expenses, e.g. Groceries.</summary>
public sealed class Category
{
    public Category(Guid id, string name, TransactionType type, string? colourHex = null)
    {
        Id = Guard.RequiredId(id, nameof(Id));
        Name = Guard.Required(name, nameof(Name), 60);
        Type = type;
        ColourHex = NormaliseColour(colourHex);
    }

    public Guid Id { get; }
    public string Name { get; private set; }
    public TransactionType Type { get; }

    /// <summary>Optional display colour such as <c>#2563EB</c>.</summary>
    public string? ColourHex { get; private set; }

    public void Rename(string name) => Name = Guard.Required(name, nameof(Name), 60);

    public void SetColour(string? colourHex) => ColourHex = NormaliseColour(colourHex);

    private static string? NormaliseColour(string? colourHex)
    {
        if (string.IsNullOrWhiteSpace(colourHex))
            return null;

        var value = colourHex.Trim();
        var isValid = value.Length == 7
            && value[0] == '#'
            && value.Skip(1).All(Uri.IsHexDigit);

        if (!isValid)
            throw new ArgumentException("Colour must be a hex value such as #2563EB.", nameof(colourHex));

        return value.ToUpperInvariant();
    }
}
