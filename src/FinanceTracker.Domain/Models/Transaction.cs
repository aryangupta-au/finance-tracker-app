using FinanceTracker.Domain.Common;
using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Domain.Models;

/// <summary>
/// A single income or expense entry. Amounts are always positive;
/// <see cref="Type"/> carries the direction, which keeps reporting and
/// CSV export unambiguous.
/// </summary>
public sealed class Transaction
{
    public Transaction(
        Guid id,
        Guid accountId,
        Guid categoryId,
        TransactionType type,
        decimal amountAud,
        DateOnly date,
        string description,
        string? notes = null,
        Guid? recurringTransactionId = null,
        DateTimeOffset? createdAtUtc = null)
    {
        Id = Guard.RequiredId(id, nameof(Id));
        AccountId = Guard.RequiredId(accountId, nameof(AccountId));
        CategoryId = Guard.RequiredId(categoryId, nameof(CategoryId));
        Type = type;
        AmountAud = Guard.PositiveAmount(amountAud, nameof(AmountAud));
        Date = date;
        Description = Guard.Required(description, nameof(Description), 160);
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        RecurringTransactionId = recurringTransactionId;
        CreatedAtUtc = createdAtUtc ?? DateTimeOffset.UtcNow;
    }

    public Guid Id { get; }
    public Guid AccountId { get; }
    public Guid CategoryId { get; }
    public TransactionType Type { get; }
    public decimal AmountAud { get; private set; }
    public DateOnly Date { get; private set; }
    public string Description { get; private set; }
    public string? Notes { get; private set; }
    public Guid? RecurringTransactionId { get; }
    public DateTimeOffset CreatedAtUtc { get; }
    public string CurrencyCode => Money.CurrencyCode;

    /// <summary>Signed value for balance maths: income positive, expense negative.</summary>
    public decimal SignedAmountAud =>
        Type == TransactionType.Income ? AmountAud : -AmountAud;

    public void Update(decimal amountAud, DateOnly date, string description, string? notes)
    {
        AmountAud = Guard.PositiveAmount(amountAud, nameof(AmountAud));
        Date = date;
        Description = Guard.Required(description, nameof(Description), 160);
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
}
