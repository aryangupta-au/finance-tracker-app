using FinanceTracker.Application.Abstractions;
using FinanceTracker.Application.Reporting;
using FinanceTracker.Application.Validation;
using FinanceTracker.Domain.Common;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Application.Services;

public sealed class BudgetService
{
    private readonly IBudgetRepository _budgets;
    private readonly ICategoryRepository _categories;
    private readonly ITransactionRepository _transactions;

    public BudgetService(
        IBudgetRepository budgets,
        ICategoryRepository categories,
        ITransactionRepository transactions)
    {
        _budgets = budgets;
        _categories = categories;
        _transactions = transactions;
    }

    public Task<IReadOnlyList<Budget>> ListAsync(CancellationToken cancellationToken = default) =>
        _budgets.ListAsync(cancellationToken);

    public async Task<Budget> CreateAsync(
        Guid categoryId,
        decimal limitAud,
        BudgetPeriod period,
        DateOnly startDate,
        CancellationToken cancellationToken = default)
    {
        new RequestValidator()
            .RequiredId(categoryId, "categoryId")
            .Positive(limitAud, "limitAud")
            .MoneyToTheCent(limitAud, "limitAud")
            .ThrowIfInvalid();

        var category = await _categories.GetByIdAsync(categoryId, cancellationToken)
            ?? throw new NotFoundException("Category", categoryId);

        if (category.Type != TransactionType.Expense)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["categoryId"] = new[] { "Budgets can only be set on expense categories." }
            });
        }

        var budget = new Budget(Guid.NewGuid(), categoryId, limitAud, period, startDate);
        await _budgets.AddAsync(budget, cancellationToken);
        return budget;
    }

    public async Task<IReadOnlyList<BudgetProgress>> ProgressAsync(
        DateOnly onDate, CancellationToken cancellationToken = default)
    {
        var budgets = await _budgets.ListAsync(cancellationToken);
        var transactions = await _transactions.ListAsync(cancellationToken: cancellationToken);
        return budgets.Select(b => b.Evaluate(transactions, onDate)).ToList();
    }

    /// <summary>
    /// Budgets at or above 80% of their limit (warning) or at/above the
    /// limit itself (exceeded), with a plain-English message for display
    /// or notification.
    /// </summary>
    public async Task<IReadOnlyList<BudgetAlert>> AlertsAsync(
        DateOnly onDate, CancellationToken cancellationToken = default)
    {
        var budgets = await _budgets.ListAsync(cancellationToken);
        var categories = await _categories.ListAsync(cancellationToken);
        var transactions = await _transactions.ListAsync(cancellationToken: cancellationToken);
        var categoryNames = categories.ToDictionary(c => c.Id, c => c.Name);

        var alerts = new List<BudgetAlert>();
        foreach (var budget in budgets)
        {
            var progress = budget.Evaluate(transactions, onDate);
            if (progress.AlertLevel == BudgetAlertLevel.None)
                continue;

            var name = categoryNames.GetValueOrDefault(budget.CategoryId, "Unknown category");
            var message = progress.AlertLevel == BudgetAlertLevel.Exceeded
                ? $"{name} budget exceeded: {Money.FormatAud(progress.SpentAud)} spent " +
                  $"of {Money.FormatAud(progress.LimitAud)}."
                : $"{name} budget is at {progress.PercentageUsed:0.#}%: " +
                  $"{Money.FormatAud(progress.RemainingAud)} remaining.";

            alerts.Add(new BudgetAlert(
                budget.Id,
                budget.CategoryId,
                name,
                progress.AlertLevel,
                progress.LimitAud,
                progress.SpentAud,
                progress.RemainingAud,
                progress.PercentageUsed,
                progress.WindowFrom,
                progress.WindowTo,
                message));
        }

        return alerts
            .OrderByDescending(a => a.Level)
            .ThenByDescending(a => a.PercentageUsed)
            .ToList();
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        _budgets.DeleteAsync(id, cancellationToken);
}
