namespace FinanceTracker.Domain.Enums;

public enum AccountType
{
    Everyday,
    Savings,
    CreditCard,
    Cash,
    Investment
}

public enum TransactionType
{
    Income,
    Expense
}

public enum BudgetPeriod
{
    Weekly,
    Fortnightly,
    Monthly
}

public enum RecurrenceFrequency
{
    Weekly,
    Fortnightly,
    Monthly,
    Quarterly,
    Yearly
}

public enum SavingsGoalStatus
{
    Active,
    Completed,
    Paused
}

public enum BudgetAlertLevel
{
    None,
    Warning,
    Exceeded
}
