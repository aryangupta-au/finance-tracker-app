using FinanceTracker.Domain.Models;

namespace FinanceTracker.Application.Abstractions;

/// <summary>
/// Repository contracts (the repository pattern). The application layer
/// depends only on these interfaces; Infrastructure supplies an in-memory
/// implementation for local runs/tests and SQL implementations for a
/// real PostgreSQL or SQL Server database.
/// </summary>
public interface IAccountRepository
{
    Task<IReadOnlyList<Account>> ListAsync(CancellationToken cancellationToken = default);
    Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Account account, CancellationToken cancellationToken = default);
    Task UpdateAsync(Account account, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ICategoryRepository
{
    Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default);
    Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Category category, CancellationToken cancellationToken = default);
    Task UpdateAsync(Category category, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ITransactionRepository
{
    Task<IReadOnlyList<Transaction>> ListAsync(
        DateOnly? from = null,
        DateOnly? to = null,
        Guid? accountId = null,
        Guid? categoryId = null,
        CancellationToken cancellationToken = default);

    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default);
    Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IBudgetRepository
{
    Task<IReadOnlyList<Budget>> ListAsync(CancellationToken cancellationToken = default);
    Task<Budget?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Budget budget, CancellationToken cancellationToken = default);
    Task UpdateAsync(Budget budget, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface ISavingsGoalRepository
{
    Task<IReadOnlyList<SavingsGoal>> ListAsync(CancellationToken cancellationToken = default);
    Task<SavingsGoal?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(SavingsGoal goal, CancellationToken cancellationToken = default);
    Task UpdateAsync(SavingsGoal goal, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IRecurringTransactionRepository
{
    Task<IReadOnlyList<RecurringTransaction>> ListAsync(CancellationToken cancellationToken = default);
    Task<RecurringTransaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(RecurringTransaction recurring, CancellationToken cancellationToken = default);
    Task UpdateAsync(RecurringTransaction recurring, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
