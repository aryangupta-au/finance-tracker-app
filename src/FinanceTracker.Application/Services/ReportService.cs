using FinanceTracker.Application.Abstractions;
using FinanceTracker.Application.Reporting;
using FinanceTracker.Application.Validation;
using FinanceTracker.Domain.Common;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Application.Services;

public sealed class ReportService
{
    private readonly ITransactionRepository _transactions;
    private readonly ICategoryRepository _categories;

    public ReportService(ITransactionRepository transactions, ICategoryRepository categories)
    {
        _transactions = transactions;
        _categories = categories;
    }

    /// <summary>
    /// Monthly summary: total income, total expenses, net position,
    /// savings rate and a per-category breakdown for both sides.
    /// </summary>
    public async Task<MonthlyReport> MonthlyAsync(
        int year, int month, CancellationToken cancellationToken = default)
    {
        if (month is < 1 or > 12)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["month"] = new[] { "Month must be between 1 and 12." }
            });
        }

        if (year is < 2000 or > 2100)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                ["year"] = new[] { "Year must be between 2000 and 2100." }
            });
        }

        var from = new DateOnly(year, month, 1);
        var to = from.AddMonths(1).AddDays(-1);

        var transactions = await _transactions.ListAsync(
            from, to, cancellationToken: cancellationToken);
        var categories = await _categories.ListAsync(cancellationToken);
        var categoryNames = categories.ToDictionary(c => c.Id, c => c.Name);

        var income = transactions.Where(t => t.Type == TransactionType.Income).ToList();
        var expenses = transactions.Where(t => t.Type == TransactionType.Expense).ToList();

        var totalIncome = Money.RoundToCents(income.Sum(t => t.AmountAud));
        var totalExpenses = Money.RoundToCents(expenses.Sum(t => t.AmountAud));
        var net = Money.RoundToCents(totalIncome - totalExpenses);
        var savingsRate = totalIncome == 0m
            ? 0m
            : Money.RoundToCents(net / totalIncome * 100m);

        return new MonthlyReport(
            year,
            month,
            totalIncome,
            totalExpenses,
            net,
            savingsRate,
            transactions.Count,
            Breakdown(income, totalIncome, categoryNames),
            Breakdown(expenses, totalExpenses, categoryNames));
    }

    private static IReadOnlyList<CategoryTotal> Breakdown(
        IReadOnlyList<Transaction> transactions,
        decimal typeTotal,
        IReadOnlyDictionary<Guid, string> categoryNames)
    {
        return transactions
            .GroupBy(t => new { t.CategoryId, t.Type })
            .Select(group =>
            {
                var total = Money.RoundToCents(group.Sum(t => t.AmountAud));
                return new CategoryTotal(
                    group.Key.CategoryId,
                    categoryNames.GetValueOrDefault(group.Key.CategoryId, "Unknown category"),
                    group.Key.Type,
                    total,
                    group.Count(),
                    typeTotal == 0m ? 0m : Money.RoundToCents(total / typeTotal * 100m));
            })
            .OrderByDescending(c => c.TotalAud)
            .ToList();
    }
}
