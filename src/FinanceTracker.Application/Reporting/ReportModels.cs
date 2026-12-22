using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Application.Reporting;

/// <summary>Total for one category inside a report period.</summary>
public sealed record CategoryTotal(
    Guid CategoryId,
    string CategoryName,
    TransactionType Type,
    decimal TotalAud,
    int TransactionCount,
    decimal PercentageOfType);

/// <summary>Income, expenses and net position for one calendar month.</summary>
public sealed record MonthlyReport(
    int Year,
    int Month,
    decimal TotalIncomeAud,
    decimal TotalExpensesAud,
    decimal NetAud,
    decimal SavingsRatePercentage,
    int TransactionCount,
    IReadOnlyList<CategoryTotal> IncomeByCategory,
    IReadOnlyList<CategoryTotal> ExpensesByCategory);

/// <summary>One budget that has crossed its warning or exceeded threshold.</summary>
public sealed record BudgetAlert(
    Guid BudgetId,
    Guid CategoryId,
    string CategoryName,
    BudgetAlertLevel Level,
    decimal LimitAud,
    decimal SpentAud,
    decimal RemainingAud,
    decimal PercentageUsed,
    DateOnly WindowFrom,
    DateOnly WindowTo,
    string Message);
