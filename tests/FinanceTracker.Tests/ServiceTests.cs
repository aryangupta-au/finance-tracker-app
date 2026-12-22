using FinanceTracker.Application.Services;
using FinanceTracker.Application.Validation;
using FinanceTracker.Domain.Enums;
using Xunit;

namespace FinanceTracker.Tests;

public sealed class ServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    [Fact]
    public async Task CreateTransaction_RejectsCategoryTypeMismatch()
    {
        var fixture = new TestFixture();
        var (accountId, _, groceries, _) = await fixture.SeedBasicsAsync();

        var exception = await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Transactions.CreateAsync(
                new CreateTransactionRequest(
                    accountId, groceries.Id, TransactionType.Income,
                    100m, Today, "Wrong type"),
                Today));

        Assert.Contains("categoryId", exception.Errors.Keys);
    }

    [Fact]
    public async Task CreateTransaction_RejectsFutureDate()
    {
        var fixture = new TestFixture();
        var (accountId, _, groceries, _) = await fixture.SeedBasicsAsync();

        await Assert.ThrowsAsync<ValidationException>(() =>
            fixture.Transactions.CreateAsync(
                new CreateTransactionRequest(
                    accountId, groceries.Id, TransactionType.Expense,
                    50m, Today.AddDays(1), "Future groceries"),
                Today));
    }

    [Fact]
    public async Task BudgetAlerts_FlagWarningAndExceededBudgets()
    {
        var fixture = new TestFixture();
        var (accountId, _, groceries, dining) = await fixture.SeedBasicsAsync();
        var monthStart = new DateOnly(2026, 12, 1);

        await fixture.Budgets.CreateAsync(groceries.Id, 200m, BudgetPeriod.Monthly, monthStart);
        await fixture.Budgets.CreateAsync(dining.Id, 100m, BudgetPeriod.Monthly, monthStart);

        // Groceries: 170 / 200 = 85% -> warning. Dining: 120 / 100 -> exceeded.
        await fixture.Transactions.CreateAsync(new CreateTransactionRequest(
            accountId, groceries.Id, TransactionType.Expense, 170m, Today, "Groceries"), Today);
        await fixture.Transactions.CreateAsync(new CreateTransactionRequest(
            accountId, dining.Id, TransactionType.Expense, 120m, Today, "Dinner"), Today);

        var alerts = await fixture.Budgets.AlertsAsync(Today);

        Assert.Equal(2, alerts.Count);
        Assert.Equal(BudgetAlertLevel.Exceeded, alerts[0].Level);
        Assert.Equal("Dining Out", alerts[0].CategoryName);
        Assert.Equal(BudgetAlertLevel.Warning, alerts[1].Level);
        Assert.Equal(30m, alerts[1].RemainingAud);
    }

    [Fact]
    public async Task MonthlyReport_CalculatesNetAndSavingsRate()
    {
        var fixture = new TestFixture();
        var (accountId, salary, groceries, _) = await fixture.SeedBasicsAsync();

        await fixture.Transactions.CreateAsync(new CreateTransactionRequest(
            accountId, salary.Id, TransactionType.Income, 4_000m,
            new DateOnly(2026, 12, 1), "Salary"), Today);
        await fixture.Transactions.CreateAsync(new CreateTransactionRequest(
            accountId, groceries.Id, TransactionType.Expense, 600m,
            new DateOnly(2026, 12, 5), "Groceries"), Today);
        // Different month: must not be counted.
        await fixture.Transactions.CreateAsync(new CreateTransactionRequest(
            accountId, groceries.Id, TransactionType.Expense, 999m,
            new DateOnly(2026, 11, 5), "November groceries"), Today);

        var report = await fixture.Reports.MonthlyAsync(2026, 12);

        Assert.Equal(4_000m, report.TotalIncomeAud);
        Assert.Equal(600m, report.TotalExpensesAud);
        Assert.Equal(3_400m, report.NetAud);
        Assert.Equal(85m, report.SavingsRatePercentage);
        Assert.Equal(2, report.TransactionCount);
        Assert.Single(report.ExpensesByCategory);
        Assert.Equal(100m, report.ExpensesByCategory[0].PercentageOfType);
    }

    [Fact]
    public async Task Recurring_GeneratesEachDueOccurrenceOnce()
    {
        var fixture = new TestFixture();
        var (accountId, _, groceries, _) = await fixture.SeedBasicsAsync();

        await fixture.Recurring.CreateAsync(new CreateRecurringTransactionRequest(
            accountId, groceries.Id, TransactionType.Expense, 80m,
            "Weekly groceries", RecurrenceFrequency.Weekly, new DateOnly(2026, 12, 1)));

        var firstRun = await fixture.Recurring.GenerateDueTransactionsAsync(Today);
        var secondRun = await fixture.Recurring.GenerateDueTransactionsAsync(Today);

        // 1, 8, 15 and 22 December are due; the next is 29 December.
        Assert.Equal(4, firstRun.Count);
        Assert.Empty(secondRun);
    }

    [Fact]
    public async Task CsvExport_EscapesCommasAndQuotes()
    {
        var fixture = new TestFixture();
        var (accountId, _, groceries, _) = await fixture.SeedBasicsAsync();

        await fixture.Transactions.CreateAsync(new CreateTransactionRequest(
            accountId, groceries.Id, TransactionType.Expense, 25.50m,
            Today, "Milk, bread \"sourdough\""), Today);

        var csv = await fixture.CsvExport.ExportTransactionsAsync();

        Assert.Contains("Date,Description,Account,Category,Type,Amount (AUD)", csv);
        Assert.Contains("\"Milk, bread \"\"sourdough\"\"\"", csv);
        Assert.Contains("-25.50", csv);
    }

    [Fact]
    public async Task SavingsGoal_ContributionUpdatesProgress()
    {
        var fixture = new TestFixture();
        var goal = await fixture.Goals.CreateAsync("Emergency fund", 5_000m, 1_000m, null);

        var updated = await fixture.Goals.ContributeAsync(goal.Id, 500m);

        Assert.Equal(1_500m, updated.SavedAmountAud);
        Assert.Equal(30m, updated.PercentageComplete);
        Assert.Equal(3_500m, updated.RemainingAud);
    }

    [Fact]
    public async Task AccountSummary_ReflectsTransactionBalance()
    {
        var fixture = new TestFixture();
        var (accountId, salary, groceries, _) = await fixture.SeedBasicsAsync();

        await fixture.Transactions.CreateAsync(new CreateTransactionRequest(
            accountId, salary.Id, TransactionType.Income, 2_000m, Today, "Salary"), Today);
        await fixture.Transactions.CreateAsync(new CreateTransactionRequest(
            accountId, groceries.Id, TransactionType.Expense, 250m, Today, "Groceries"), Today);

        var summary = await fixture.Accounts.GetAsync(accountId);

        // Opening 1,000 + 2,000 - 250.
        Assert.Equal(2_750m, summary.CurrentBalanceAud);
        Assert.Equal("AUD", summary.CurrencyCode);
    }
}
