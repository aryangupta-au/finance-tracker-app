namespace FinanceTracker.Domain.Common;

/// <summary>Small, framework-free validation helpers shared by domain models.</summary>
public static class Guard
{
    public static string Required(string? value, string fieldName, int maxLength = 120)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"{fieldName} is required.", fieldName);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new ArgumentException($"{fieldName} must be {maxLength} characters or fewer.", fieldName);

        return trimmed;
    }

    public static decimal PositiveAmount(decimal value, string fieldName = "Amount")
    {
        if (value <= 0m)
            throw new ArgumentOutOfRangeException(fieldName, value, $"{fieldName} must be greater than zero.");

        // Money is stored to the cent. Reject silent rounding of user input.
        if (decimal.Round(value, 2) != value)
            throw new ArgumentException($"{fieldName} must have at most two decimal places.", fieldName);

        return value;
    }

    public static decimal NonNegativeAmount(decimal value, string fieldName = "Amount")
    {
        if (value < 0m)
            throw new ArgumentOutOfRangeException(fieldName, value, $"{fieldName} cannot be negative.");

        if (decimal.Round(value, 2) != value)
            throw new ArgumentException($"{fieldName} must have at most two decimal places.", fieldName);

        return value;
    }

    public static Guid RequiredId(Guid value, string fieldName)
    {
        if (value == Guid.Empty)
            throw new ArgumentException($"{fieldName} is required.", fieldName);

        return value;
    }
}
