using FinanceTracker.Application.Services;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;
using FinanceTracker.Infrastructure.Repositories;

namespace FinanceTracker.Tests;

/// <summary>
/// Wires the real services to the in-memory repositories so tests cover
/// domain rules and application behaviour together, with no database.
/// All data created here is fictional test data.
/// </summary>
public sealed class TestFixture
{
    public TestFixture()
    {
        Store = new InMemoryStore();
        Accounts = new AccountService(
            new InMemoryAccountRepository(Store),
            new InMemoryTransactionRepository(Store));
        Categories = new CategoryService(new InMemoryCategoryRepository(Store));
        Transactions = new TransactionService(
            new InMemoryTransactionRepository(Store),
            new InMemoryAccountRepository(Store),
            new InMemoryCategoryRepository(Store));
        Budgets = new BudgetService(
            new InMemoryBudgetRepository(Store),
            new InMemoryCategoryRepository(Store),
            new InMemoryTransactionRepository(Store));
        Goals = new SavingsGoalService(new InMemorySavingsGoalRepository(Store));
        Recurring = new RecurringTransactionService(
            new InMemoryRecurringTransactionRepository(Store),
            new InMemoryTransactionRepository(Store));
        Reports = new ReportService(
            new InMemoryTransactionRepository(Store),
            new InMemoryCategoryRepository(Store));
        CsvExport = new CsvExportService(
            new InMemoryTransactionRepository(Store),
            new InMemoryAccountRepository(Store),
            new InMemoryCategoryRepository(Store));
    }

    public InMemoryStore Store { get; }
    public AccountService Accounts { get; }
    public CategoryService Categories { get; }
    public TransactionService Transactions { get; }
    public BudgetService Budgets { get; }
    public SavingsGoalService Goals { get; }
    public RecurringTransactionService Recurring { get; }
    public ReportService Reports { get; }
    public CsvExportService CsvExport { get; }

    public async Task<(Guid AccountId, Category Salary, Category Groceries, Category Dining)>
        SeedBasicsAsync()
    {
        var account = await Accounts.CreateAsync("Everyday (test)", AccountType.Everyday, 1_000m);
        var salary = await Categories.CreateAsync("Salary", TransactionType.Income, "#16A34A");
        var groceries = await Categories.CreateAsync("Groceries", TransactionType.Expense, "#2563EB");
        var dining = await Categories.CreateAsync("Dining Out", TransactionType.Expense, "#DB2777");
        return (account.Id, salary, groceries, dining);
    }
}
