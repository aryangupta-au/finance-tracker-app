namespace FinanceTracker.Application.Validation;

/// <summary>
/// Raised when a request fails application-level validation. Carries a
/// field-by-field error map so the API can return a clear 400 response.
/// </summary>
public sealed class ValidationException : Exception
{
    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; }
}

/// <summary>Raised when a requested record does not exist.</summary>
public sealed class NotFoundException : Exception
{
    public NotFoundException(string resource, Guid id)
        : base($"{resource} '{id}' was not found.")
    {
        Resource = resource;
        Id = id;
    }

    public string Resource { get; }
    public Guid Id { get; }
}
