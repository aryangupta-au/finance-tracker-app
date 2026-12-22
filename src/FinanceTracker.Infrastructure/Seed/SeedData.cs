using FinanceTracker.Application.Abstractions;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;
using FinanceTracker.Infrastructure.Repositories;

namespace FinanceTracker.Infrastructure.Seed;

/// <summary>
/// Fictional demo data so the API returns something useful on first run.
/// Every name, account and amount here is invented for demonstration —
/// it is not real financial data and must not be presented as such.
/// </summary>
public static class SeedData
{
    public static async Task SeedInMemoryAsync(
        InMemoryStore store,
        DateOnly? today = null,
        CancellationToken cancellationToken = default)
    {
        if (!store.IsEmpty)
            return;

        var referenceDate = today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(referenceDate.Year, referenceDate.Month, 1);

        IAccountRepository accounts = new InMemoryAccountRepository(store);
        ICategoryRepository categories = new InMemoryCategoryRepository(store);
        ITransactionRepository transactions = new InMemoryTransactionRepository(store);
        IBudgetRepository budgets = new InMemoryBudgetRepository(store);
        ISavingsGoalRepository goals = new InMemorySavingsGoalRepository(store);
        IRecurringTransactionRepository recurring = new InMemoryRecurringTransactionRepository(store);

        var everyday = new Account(
            Guid.NewGuid(), "Everyday Account (demo)", AccountType.Everyday, 2_450.00m);
        var savings = new Account(
            Guid.NewGuid(), "Savings Account (demo)", AccountType.Savings, 8_900.00m);
        await accounts.AddAsync(everyday, cancellationToken);
        await accounts.AddAsync(savings, cancellationToken);

        var salary = new Category(Guid.NewGuid(), "Salary", TransactionType.Income, "#16A34A");
        var groceries = new Category(Guid.NewGuid(), "Groceries", TransactionType.Expense, "#2563EB");
        var rent = new Category(Guid.NewGuid(), "Rent", TransactionType.Expense, "#7C3AED");
        var transport = new Category(Guid.NewGuid(), "Transport", TransactionType.Expense, "#EA580C");
        var dining = new Category(Guid.NewGuid(), "Dining Out", TransactionType.Expense, "#DB2777");
        var utilities = new Category(Guid.NewGuid(), "Utilities", TransactionType.Expense, "#0891B2");

        foreach (var category in new[] { salary, groceries, rent, transport, dining, utilities })
            await categories.AddAsync(category, cancellationToken);

        // Fictional transactions for the current month, clamped so none
        // are dated in the future when seeded early in the month.
        DateOnly Day(int day) =>
            monthStart.AddDays(Math.Min(day, referenceDate.Day) - 1);

        var demoTransactions = new[]
        {
            new Transaction(Guid.NewGuid(), everyday.Id, salary.Id, TransactionType.Income,
                3_850.00m, Day(1), "Monthly salary (fictional)"),
            new Transaction(Guid.NewGuid(), everyday.Id, rent.Id, TransactionType.Expense,
                1_650.00m, Day(2), "Rent (fictional)"),
            new Transaction(Guid.NewGuid(), everyday.Id, groceries.Id, TransactionType.Expense,
                186.40m, Day(3), "Weekly groceries (fictional)"),
            new Transaction(Guid.NewGuid(), everyday.Id, transport.Id, TransactionType.Expense,
                52.00m, Day(4), "Public transport top-up (fictional)"),
            new Transaction(Guid.NewGuid(), everyday.Id, dining.Id, TransactionType.Expense,
                64.50m, Day(5), "Dinner with friends (fictional)"),
            new Transaction(Guid.NewGuid(), everyday.Id, utilities.Id, TransactionType.Expense,
                118.75m, Day(6), "Electricity bill (fictional)"),
            new Transaction(Guid.NewGuid(), everyday.Id, groceries.Id, TransactionType.Expense,
                142.20m, Day(10), "Weekly groceries (fictional)")
        };

        foreach (var transaction in demoTransactions)
            await transactions.AddAsync(transaction, cancellationToken);

        await budgets.AddAsync(
            new Budget(Guid.NewGuid(), groceries.Id, 600.00m, BudgetPeriod.Monthly, monthStart),
            cancellationToken);
        await budgets.AddAsync(
            new Budget(Guid.NewGuid(), dining.Id, 200.00m, BudgetPeriod.Monthly, monthStart),
            cancellationToken);

        await goals.AddAsync(
            new SavingsGoal(
                Guid.NewGuid(),
                "Emergency fund (demo)",
                targetAmountAud: 10_000.00m,
                savedAmountAud: 4_250.00m,
                targetDate: referenceDate.AddMonths(8)),
            cancellationToken);
        await goals.AddAsync(
            new SavingsGoal(
                Guid.NewGuid(),
                "Holiday (demo)",
                targetAmountAud: 3_500.00m,
                savedAmountAud: 1_100.00m,
                targetDate: referenceDate.AddMonths(5)),
            cancellationToken);

        await recurring.AddAsync(
            new RecurringTransaction(
                Guid.NewGuid(), everyday.Id, rent.Id, TransactionType.Expense,
                1_650.00m, "Rent (fictional)", RecurrenceFrequency.Monthly,
                monthStart.AddMonths(1).AddDays(1)),
            cancellationToken);
        await recurring.AddAsync(
            new RecurringTransaction(
                Guid.NewGuid(), everyday.Id, salary.Id, TransactionType.Income,
                3_850.00m, "Monthly salary (fictional)", RecurrenceFrequency.Monthly,
                monthStart.AddMonths(1)),
            cancellationToken);
    }
}
