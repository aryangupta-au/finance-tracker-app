using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;
using Xunit;

namespace FinanceTracker.Tests;

public sealed class DomainTests
{
    [Fact]
    public void Transaction_RejectsZeroOrNegativeAmount()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Transaction(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            TransactionType.Expense, 0m, new DateOnly(2026, 12, 1), "Test"));
    }

    [Fact]
    public void Transaction_RejectsAmountWithMoreThanTwoDecimalPlaces()
    {
        Assert.Throws<ArgumentException>(() => new Transaction(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            TransactionType.Expense, 10.999m, new DateOnly(2026, 12, 1), "Test"));
    }

    [Fact]
    public void Transaction_SignedAmountIsNegativeForExpenses()
    {
        var transaction = new Transaction(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            TransactionType.Expense, 42.50m, new DateOnly(2026, 12, 1), "Groceries");

        Assert.Equal(-42.50m, transaction.SignedAmountAud);
    }

    [Fact]
    public void Account_BalanceCombinesOpeningBalanceAndTransactions()
    {
        var account = new Account(Guid.NewGuid(), "Everyday", AccountType.Everyday, 1_000m);
        var categoryId = Guid.NewGuid();
        var transactions = new[]
        {
            new Transaction(Guid.NewGuid(), account.Id, categoryId,
                TransactionType.Income, 500m, new DateOnly(2026, 12, 1), "Pay"),
            new Transaction(Guid.NewGuid(), account.Id, categoryId,
                TransactionType.Expense, 125.25m, new DateOnly(2026, 12, 2), "Groceries"),
            // Belongs to a different account and must be ignored.
            new Transaction(Guid.NewGuid(), Guid.NewGuid(), categoryId,
                TransactionType.Expense, 999m, new DateOnly(2026, 12, 2), "Other")
        };

        Assert.Equal(1_374.75m, account.CalculateBalance(transactions));
    }

    [Fact]
    public void Category_RejectsInvalidColour()
    {
        Assert.Throws<ArgumentException>(() =>
            new Category(Guid.NewGuid(), "Groceries", TransactionType.Expense, "blue"));
    }

    [Fact]
    public void SavingsGoal_CompletesWhenTargetReached()
    {
        var goal = new SavingsGoal(Guid.NewGuid(), "Emergency fund", 1_000m, 900m);

        goal.Contribute(150m);

        Assert.Equal(SavingsGoalStatus.Completed, goal.Status);
        Assert.Equal(0m, goal.RemainingAud);
        Assert.Equal(100m, goal.PercentageComplete);
    }

    [Fact]
    public void SavingsGoal_RejectsWithdrawalAboveSavedAmount()
    {
        var goal = new SavingsGoal(Guid.NewGuid(), "Holiday", 1_000m, 100m);

        Assert.Throws<InvalidOperationException>(() => goal.Withdraw(150m));
    }

    [Fact]
    public void SavingsGoal_RequiredMonthlyContributionRoundsToCents()
    {
        var goal = new SavingsGoal(
            Guid.NewGuid(), "Holiday", 1_200m, 0m, new DateOnly(2027, 6, 1));

        var monthly = goal.RequiredMonthlyContribution(new DateOnly(2026, 12, 1));

        Assert.Equal(200m, monthly);
    }

    [Theory]
    [InlineData(RecurrenceFrequency.Weekly, "2026-12-08")]
    [InlineData(RecurrenceFrequency.Fortnightly, "2026-12-15")]
    [InlineData(RecurrenceFrequency.Monthly, "2027-01-01")]
    [InlineData(RecurrenceFrequency.Quarterly, "2027-03-01")]
    [InlineData(RecurrenceFrequency.Yearly, "2027-12-01")]
    public void RecurringTransaction_AdvancesByFrequency(
        RecurrenceFrequency frequency, string expected)
    {
        var recurring = new RecurringTransaction(
            Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            TransactionType.Expense, 50m, "Subscription",
            frequency, new DateOnly(2026, 12, 1));

        Assert.Equal(DateOnly.Parse(expected), recurring.Advance(new DateOnly(2026, 12, 1)));
    }
}
