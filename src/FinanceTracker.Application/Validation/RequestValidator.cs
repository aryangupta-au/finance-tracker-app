namespace FinanceTracker.Application.Validation;

/// <summary>
/// Collects validation errors instead of failing on the first one, so a
/// client can fix every problem in a single round trip.
/// </summary>
public sealed class RequestValidator
{
    private readonly Dictionary<string, List<string>> _errors = new();

    public bool IsValid => _errors.Count == 0;

    public RequestValidator Required(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            Add(field, $"{field} is required.");
        return this;
    }

    public RequestValidator MaxLength(string? value, string field, int maxLength)
    {
        if (value is not null && value.Trim().Length > maxLength)
            Add(field, $"{field} must be {maxLength} characters or fewer.");
        return this;
    }

    public RequestValidator Positive(decimal value, string field)
    {
        if (value <= 0m)
            Add(field, $"{field} must be greater than zero.");
        return this;
    }

    public RequestValidator NonNegative(decimal value, string field)
    {
        if (value < 0m)
            Add(field, $"{field} cannot be negative.");
        return this;
    }

    public RequestValidator MoneyToTheCent(decimal value, string field)
    {
        if (decimal.Round(value, 2) != value)
            Add(field, $"{field} must have at most two decimal places.");
        return this;
    }

    public RequestValidator RequiredId(Guid value, string field)
    {
        if (value == Guid.Empty)
            Add(field, $"{field} is required.");
        return this;
    }

    public RequestValidator DateNotInFuture(DateOnly value, string field, DateOnly today)
    {
        if (value > today)
            Add(field, $"{field} cannot be in the future.");
        return this;
    }

    public RequestValidator Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = new List<string>();
            _errors[field] = messages;
        }

        messages.Add(message);
        return this;
    }

    public void ThrowIfInvalid()
    {
        if (!IsValid)
        {
            throw new ValidationException(
                _errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
        }
    }
}
