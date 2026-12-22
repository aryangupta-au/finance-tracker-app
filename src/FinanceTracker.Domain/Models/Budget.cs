using FinanceTracker.Domain.Common;
using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Domain.Models;

/// <summary>A spending limit for one expense category over a period.</summary>
public sealed class Budget
{
    /// <summary>Fraction of the limit at which a warning alert is raised.</summary>
    public const decimal WarningThreshold = 0.80m;

    public Budget(
        Guid id,
        Guid categoryId,
        decimal limitAud,
        BudgetPeriod period,
        DateOnly startDate)
    {
        Id = Guard.RequiredId(id, nameof(Id));
        CategoryId = Guard.RequiredId(categoryId, nameof(CategoryId));
        LimitAud = Guard.PositiveAmount(limitAud, nameof(LimitAud));
        Period = period;
        StartDate = startDate;
    }

    public Guid Id { get; }
    public Guid CategoryId { get; }
    public decimal LimitAud { get; private set; }
    public BudgetPeriod Period { get; }
    public DateOnly StartDate { get; }

    public void ChangeLimit(decimal limitAud) =>
        LimitAud = Guard.PositiveAmount(limitAud, nameof(LimitAud));

    /// <summary>
    /// Inclusive date window containing <paramref name="onDate"/>, aligned
    /// to <see cref="StartDate"/> so weekly/fortnightly budgets stay stable.
    /// Monthly budgets align to the calendar month of <paramref name="onDate"/>.
    /// </summary>
    public (DateOnly From, DateOnly To) WindowContaining(DateOnly onDate)
    {
        if (Period == BudgetPeriod.Monthly)
        {
            var from = new DateOnly(onDate.Year, onDate.Month, 1);
            return (from, from.AddMonths(1).AddDays(-1));
        }

        var lengthDays = Period == BudgetPeriod.Weekly ? 7 : 14;
        var elapsed = onDate.DayNumber - StartDate.DayNumber;
        var windowIndex = elapsed >= 0
            ? elapsed / lengthDays
            : -((-elapsed + lengthDays - 1) / lengthDays);
        var start = StartDate.AddDays(windowIndex * lengthDays);
        return (start, start.AddDays(lengthDays - 1));
    }

    public BudgetProgress Evaluate(IEnumerable<Transaction> transactions, DateOnly onDate)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        var (from, to) = WindowContaining(onDate);
        var spent = transactions
            .Where(t => t.CategoryId == CategoryId
                        && t.Type == TransactionType.Expense
                        && t.Date >= from
                        && t.Date <= to)
            .Sum(t => t.AmountAud);

        return new BudgetProgress(Id, CategoryId, LimitAud, Money.RoundToCents(spent), from, to);
    }
}

/// <summary>Immutable snapshot of how a budget is tracking in its window.</summary>
public sealed record BudgetProgress(
    Guid BudgetId,
    Guid CategoryId,
    decimal LimitAud,
    decimal SpentAud,
    DateOnly WindowFrom,
    DateOnly WindowTo)
{
    public decimal RemainingAud => Money.RoundToCents(LimitAud - SpentAud);

    public decimal PercentageUsed =>
        LimitAud == 0m ? 0m : Money.RoundToCents(SpentAud / LimitAud * 100m);

    public BudgetAlertLevel AlertLevel =>
        SpentAud >= LimitAud
            ? BudgetAlertLevel.Exceeded
            : SpentAud >= LimitAud * Budget.WarningThreshold
                ? BudgetAlertLevel.Warning
                : BudgetAlertLevel.None;
}
