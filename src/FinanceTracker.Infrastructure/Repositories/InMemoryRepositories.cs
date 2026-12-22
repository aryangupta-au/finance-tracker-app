using FinanceTracker.Application.Abstractions;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Infrastructure.Repositories;

/// <summary>
/// Thread-safe in-memory store used for local runs, demos and tests.
/// Data lives only for the lifetime of the process; swap in the SQL
/// repositories (same interfaces) for persistent storage.
/// </summary>
public sealed class InMemoryStore
{
    internal object Gate { get; } = new();
    internal Dictionary<Guid, Account> Accounts { get; } = new();
    internal Dictionary<Guid, Category> Categories { get; } = new();
    internal Dictionary<Guid, Transaction> Transactions { get; } = new();
    internal Dictionary<Guid, Budget> Budgets { get; } = new();
    internal Dictionary<Guid, SavingsGoal> SavingsGoals { get; } = new();
    internal Dictionary<Guid, RecurringTransaction> RecurringTransactions { get; } = new();

    public bool IsEmpty
    {
        get
        {
            lock (Gate)
            {
                return Accounts.Count == 0 && Categories.Count == 0;
            }
        }
    }
}

public sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly InMemoryStore _store;
    public InMemoryAccountRepository(InMemoryStore store) => _store = store;

    public Task<IReadOnlyList<Account>> ListAsync(CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult<IReadOnlyList<Account>>(
                _store.Accounts.Values.OrderBy(a => a.Name).ToList());
        }
    }

    public Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.Accounts.GetValueOrDefault(id));
        }
    }

    public Task AddAsync(Account account, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            _store.Accounts[account.Id] = account;
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(Account account, CancellationToken cancellationToken = default) =>
        AddAsync(account, cancellationToken);

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.Accounts.Remove(id));
        }
    }
}

public sealed class InMemoryCategoryRepository : ICategoryRepository
{
    private readonly InMemoryStore _store;
    public InMemoryCategoryRepository(InMemoryStore store) => _store = store;

    public Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult<IReadOnlyList<Category>>(
                _store.Categories.Values.OrderBy(c => c.Type).ThenBy(c => c.Name).ToList());
        }
    }

    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.Categories.GetValueOrDefault(id));
        }
    }

    public Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            _store.Categories[category.Id] = category;
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(Category category, CancellationToken cancellationToken = default) =>
        AddAsync(category, cancellationToken);

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.Categories.Remove(id));
        }
    }
}

public sealed class InMemoryTransactionRepository : ITransactionRepository
{
    private readonly InMemoryStore _store;
    public InMemoryTransactionRepository(InMemoryStore store) => _store = store;

    public Task<IReadOnlyList<Transaction>> ListAsync(
        DateOnly? from = null,
        DateOnly? to = null,
        Guid? accountId = null,
        Guid? categoryId = null,
        CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            IReadOnlyList<Transaction> result = _store.Transactions.Values
                .Where(t => from is null || t.Date >= from.Value)
                .Where(t => to is null || t.Date <= to.Value)
                .Where(t => accountId is null || t.AccountId == accountId.Value)
                .Where(t => categoryId is null || t.CategoryId == categoryId.Value)
                .OrderByDescending(t => t.Date)
                .ThenBy(t => t.Description)
                .ToList();
            return Task.FromResult(result);
        }
    }

    public Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.Transactions.GetValueOrDefault(id));
        }
    }

    public Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            _store.Transactions[transaction.Id] = transaction;
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken = default) =>
        AddAsync(transaction, cancellationToken);

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.Transactions.Remove(id));
        }
    }
}

public sealed class InMemoryBudgetRepository : IBudgetRepository
{
    private readonly InMemoryStore _store;
    public InMemoryBudgetRepository(InMemoryStore store) => _store = store;

    public Task<IReadOnlyList<Budget>> ListAsync(CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult<IReadOnlyList<Budget>>(_store.Budgets.Values.ToList());
        }
    }

    public Task<Budget?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.Budgets.GetValueOrDefault(id));
        }
    }

    public Task AddAsync(Budget budget, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            _store.Budgets[budget.Id] = budget;
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(Budget budget, CancellationToken cancellationToken = default) =>
        AddAsync(budget, cancellationToken);

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.Budgets.Remove(id));
        }
    }
}

public sealed class InMemorySavingsGoalRepository : ISavingsGoalRepository
{
    private readonly InMemoryStore _store;
    public InMemorySavingsGoalRepository(InMemoryStore store) => _store = store;

    public Task<IReadOnlyList<SavingsGoal>> ListAsync(CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult<IReadOnlyList<SavingsGoal>>(
                _store.SavingsGoals.Values.OrderBy(g => g.Name).ToList());
        }
    }

    public Task<SavingsGoal?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.SavingsGoals.GetValueOrDefault(id));
        }
    }

    public Task AddAsync(SavingsGoal goal, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            _store.SavingsGoals[goal.Id] = goal;
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(SavingsGoal goal, CancellationToken cancellationToken = default) =>
        AddAsync(goal, cancellationToken);

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.SavingsGoals.Remove(id));
        }
    }
}

public sealed class InMemoryRecurringTransactionRepository : IRecurringTransactionRepository
{
    private readonly InMemoryStore _store;
    public InMemoryRecurringTransactionRepository(InMemoryStore store) => _store = store;

    public Task<IReadOnlyList<RecurringTransaction>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult<IReadOnlyList<RecurringTransaction>>(
                _store.RecurringTransactions.Values.OrderBy(r => r.NextDueDate).ToList());
        }
    }

    public Task<RecurringTransaction?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.RecurringTransactions.GetValueOrDefault(id));
        }
    }

    public Task AddAsync(
        RecurringTransaction recurring, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            _store.RecurringTransactions[recurring.Id] = recurring;
        }

        return Task.CompletedTask;
    }

    public Task UpdateAsync(
        RecurringTransaction recurring, CancellationToken cancellationToken = default) =>
        AddAsync(recurring, cancellationToken);

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_store.Gate)
        {
            return Task.FromResult(_store.RecurringTransactions.Remove(id));
        }
    }
}
