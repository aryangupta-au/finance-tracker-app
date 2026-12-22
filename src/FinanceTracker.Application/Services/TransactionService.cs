using FinanceTracker.Application.Abstractions;
using FinanceTracker.Application.Validation;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Application.Services;

public sealed record CreateTransactionRequest(
    Guid AccountId,
    Guid CategoryId,
    TransactionType Type,
    decimal AmountAud,
    DateOnly Date,
    string Description,
    string? Notes = null);

public sealed class TransactionService
{
    private readonly ITransactionRepository _transactions;
    private readonly IAccountRepository _accounts;
    private readonly ICategoryRepository _categories;

    public TransactionService(
        ITransactionRepository transactions,
        IAccountRepository accounts,
        ICategoryRepository categories)
    {
        _transactions = transactions;
        _accounts = accounts;
        _categories = categories;
    }

    public Task<IReadOnlyList<Transaction>> ListAsync(
        DateOnly? from = null,
        DateOnly? to = null,
        Guid? accountId = null,
        Guid? categoryId = null,
        CancellationToken cancellationToken = default)
    {
        if (from is not null && to is not null && from.Value > to.Value)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["from"] = new[] { "The from date cannot be after the to date." }
            });
        }

        return _transactions.ListAsync(from, to, accountId, categoryId, cancellationToken);
    }

    public async Task<Transaction> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _transactions.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Transaction", id);

    public async Task<Transaction> CreateAsync(
        CreateTransactionRequest request,
        DateOnly? today = null,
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
            .DateNotInFuture(request.Date, "date", today ?? DateOnly.FromDateTime(DateTime.UtcNow))
            .ThrowIfInvalid();

        var account = await _accounts.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new NotFoundException("Account", request.AccountId);

        if (account.IsArchived)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["accountId"] = new[] { "Transactions cannot be added to an archived account." }
            });
        }

        var category = await _categories.GetByIdAsync(request.CategoryId, cancellationToken)
            ?? throw new NotFoundException("Category", request.CategoryId);

        if (category.Type != request.Type)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["categoryId"] = new[]
                {
                    $"Category '{category.Name}' is for {category.Type} transactions, not {request.Type}."
                }
            });
        }

        var transaction = new Transaction(
            Guid.NewGuid(),
            request.AccountId,
            request.CategoryId,
            request.Type,
            request.AmountAud,
            request.Date,
            request.Description,
            request.Notes);

        await _transactions.AddAsync(transaction, cancellationToken);
        return transaction;
    }

    public async Task<Transaction> UpdateAsync(
        Guid id,
        decimal amountAud,
        DateOnly date,
        string description,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        new RequestValidator()
            .Positive(amountAud, "amountAud")
            .MoneyToTheCent(amountAud, "amountAud")
            .Required(description, "description")
            .MaxLength(description, "description", 160)
            .ThrowIfInvalid();

        var transaction = await GetAsync(id, cancellationToken);
        transaction.Update(amountAud, date, description, notes);
        await _transactions.UpdateAsync(transaction, cancellationToken);
        return transaction;
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _transactions.DeleteAsync(id, cancellationToken);
}
