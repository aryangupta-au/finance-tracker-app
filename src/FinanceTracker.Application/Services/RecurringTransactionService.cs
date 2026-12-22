using FinanceTracker.Application.Abstractions;
using FinanceTracker.Application.Validation;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Application.Services;

public sealed record CreateRecurringTransactionRequest(
    Guid AccountId,
    Guid CategoryId,
    TransactionType Type,
    decimal AmountAud,
    string Description,
    RecurrenceFrequency Frequency,
    DateOnly NextDueDate,
    DateOnly? EndDate = null);

public sealed class RecurringTransactionService
{
    /// <summary>
    /// Safety cap so a template left dormant for years cannot generate an
    /// unbounded number of back-dated transactions in one run.
    /// </summary>
    public const int MaxOccurrencesPerRun = 120;

    private readonly IRecurringTransactionRepository _recurring;
    private readonly ITransactionRepository _transactions;

    public RecurringTransactionService(
        IRecurringTransactionRepository recurring,
        ITransactionRepository transactions)
    {
        _recurring = recurring;
        _transactions = transactions;
    }

    public Task<IReadOnlyList<RecurringTransaction>> ListAsync(
        CancellationToken cancellationToken = default) =>
        _recurring.ListAsync(cancellationToken);

    public async Task<RecurringTransaction> CreateAsync(
        CreateRecurringTransactionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        new RequestValidator()
            .RequiredId(request.AccountId, "accountId")
            .RequiredId(request.CategoryId, "categoryId")
            .Positive(request.AmountAud, "amountAud")
            .MoneyToTheCent(request.AmountAud, "amountAud")
            .Required(request.Description, "description")
            .MaxLength(request.Description, "description", 160)
            .ThrowIfInvalid();

        if (request.EndDate is not null && request.EndDate.Value < request.NextDueDate)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["endDate"] = new[] { "End date cannot be before the next due date." }
            });
        }

        var recurring = new RecurringTransaction(
            Guid.NewGuid(),
            request.AccountId,
            request.CategoryId,
            request.Type,
            request.AmountAud,
            request.Description,
            request.Frequency,
            request.NextDueDate,
            request.EndDate);

        await _recurring.AddAsync(recurring, cancellationToken);
        return recurring;
    }

    /// <summary>
    /// Materialises every occurrence due on or before
    /// <paramref name="upToDate"/> into real transactions. Intended to be
    /// called on app start or by a scheduled job; safe to call repeatedly
    /// because each template's next due date advances as it is processed.
    /// </summary>
    public async Task<IReadOnlyList<Transaction>> GenerateDueTransactionsAsync(
        DateOnly upToDate, CancellationToken cancellationToken = default)
    {
        var templates = await _recurring.ListAsync(cancellationToken);
        var created = new List<Transaction>();

        foreach (var template in templates)
        {
            var generatedForTemplate = 0;
            while (template.IsDueOn(upToDate) && generatedForTemplate < MaxOccurrencesPerRun)
            {
                var transaction = template.MaterialiseDueOccurrence();
                await _transactions.AddAsync(transaction, cancellationToken);
                created.Add(transaction);
                generatedForTemplate++;
            }

            if (generatedForTemplate > 0)
                await _recurring.UpdateAsync(template, cancellationToken);
        }

        return created;
    }

    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var recurring = await _recurring.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Recurring transaction", id);
        recurring.Deactivate();
        await _recurring.UpdateAsync(recurring, cancellationToken);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _recurring.DeleteAsync(id, cancellationToken);
}
