using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Api.Dtos;

// Request/response shapes for the HTTP API. Keeping them separate from
// domain models means the wire format can evolve without touching the
// core logic.

public sealed record CreateAccountRequest(
    string Name,
    AccountType Type,
    decimal OpeningBalanceAud);

public sealed record RenameAccountRequest(string Name);

public sealed record CreateCategoryRequest(
    string Name,
    TransactionType Type,
    string? ColourHex);

public sealed record CreateTransactionRequestDto(
    Guid AccountId,
    Guid CategoryId,
    TransactionType Type,
    decimal AmountAud,
    DateOnly Date,
    string Description,
    string? Notes);

public sealed record UpdateTransactionRequest(
    decimal AmountAud,
    DateOnly Date,
    string Description,
    string? Notes);

public sealed record CreateBudgetRequest(
    Guid CategoryId,
    decimal LimitAud,
    BudgetPeriod Period,
    DateOnly StartDate);

public sealed record CreateSavingsGoalRequest(
    string Name,
    decimal TargetAmountAud,
    decimal SavedAmountAud,
    DateOnly? TargetDate);

public sealed record GoalAmountRequest(decimal AmountAud);

public sealed record CreateRecurringTransactionRequestDto(
    Guid AccountId,
    Guid CategoryId,
    TransactionType Type,
    decimal AmountAud,
    string Description,
    RecurrenceFrequency Frequency,
    DateOnly NextDueDate,
    DateOnly? EndDate);
