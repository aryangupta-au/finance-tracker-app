using FinanceTracker.Domain.Common;
using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Domain.Models;

/// <summary>
/// A template for a repeating income or expense, such as rent, a salary
/// or a streaming subscription. Due occurrences are materialised into
/// real <see cref="Transaction"/> records by the application service.
/// </summary>
public sealed class RecurringTransaction
{
    public RecurringTransaction(
        Guid id,
        Guid accountId,
        Guid categoryId,
        TransactionType type,
        decimal amountAud,
        string description,
        RecurrenceFrequency frequency,
        DateOnly nextDueDate,
        DateOnly? endDate = null,
        bool isActive = true)
    {
        Id = Guard.RequiredId(id, nameof(Id));
        AccountId = Guard.RequiredId(accountId, nameof(AccountId));
        CategoryId = Guard.RequiredId(categoryId, nameof(CategoryId));
        Type = type;
        AmountAud = Guard.PositiveAmount(amountAud, nameof(AmountAud));
        Description = Guard.Required(description, nameof(Description), 160);
        Frequency = frequency;
        NextDueDate = nextDueDate;
        EndDate = endDate;
        IsActive = isActive;

        if (endDate is not null && endDate.Value < nextDueDate)
            throw new ArgumentException("End date cannot be before the next due date.", nameof(endDate));
    }

    public Guid Id { get; }
    public Guid AccountId { get; }
    public Guid CategoryId { get; }
    public TransactionType Type { get; }
    public decimal AmountAud { get; private set; }
    public string Description { get; private set; }
    public RecurrenceFrequency Frequency { get; }
    public DateOnly NextDueDate { get; private set; }
    public DateOnly? EndDate { get; }
    public bool IsActive { get; private set; }

    public bool IsDueOn(DateOnly date) =>
        IsActive
        && NextDueDate <= date
        && (EndDate is null || NextDueDate <= EndDate.Value);

    public DateOnly Advance(DateOnly from) => Frequency switch
    {
        RecurrenceFrequency.Weekly => from.AddDays(7),
        RecurrenceFrequency.Fortnightly => from.AddDays(14),
        RecurrenceFrequency.Monthly => from.AddMonths(1),
        RecurrenceFrequency.Quarterly => from.AddMonths(3),
        RecurrenceFrequency.Yearly => from.AddYears(1),
        _ => throw new ArgumentOutOfRangeException(nameof(Frequency), Frequency, "Unknown frequency.")
    };

    /// <summary>
    /// Creates the transaction for the current due date and moves
    /// <see cref="NextDueDate"/> forward. Deactivates the template once
    /// the next occurrence would fall past <see cref="EndDate"/>.
    /// </summary>
    public Transaction MaterialiseDueOccurrence()
    {
        if (!IsActive)
            throw new InvalidOperationException("Recurring transaction is not active.");

        var occurrence = new Transaction(
            Guid.NewGuid(),
            AccountId,
            CategoryId,
            Type,
            AmountAud,
            NextDueDate,
            Description,
            notes: "Generated from recurring transaction.",
            recurringTransactionId: Id);

        NextDueDate = Advance(NextDueDate);
        if (EndDate is not null && NextDueDate > EndDate.Value)
            IsActive = false;

        return occurrence;
    }

    public void Deactivate() => IsActive = false;

    public void Reactivate() => IsActive = true;
}
