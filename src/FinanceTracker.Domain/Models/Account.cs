using FinanceTracker.Domain.Common;
using FinanceTracker.Domain.Enums;

namespace FinanceTracker.Domain.Models;

/// <summary>A bank, cash, card or investment account tracked by the user.</summary>
public sealed class Account
{
    public Account(
        Guid id,
        string name,
        AccountType type,
        decimal openingBalanceAud,
        bool isArchived = false,
        DateTimeOffset? createdAtUtc = null)
    {
        Id = Guard.RequiredId(id, nameof(Id));
        Name = Guard.Required(name, nameof(Name), 80);
        Type = type;
        OpeningBalanceAud = Guard.NonNegativeAmount(openingBalanceAud, nameof(OpeningBalanceAud));
        IsArchived = isArchived;
        CreatedAtUtc = createdAtUtc ?? DateTimeOffset.UtcNow;
    }

    public Guid Id { get; }
    public string Name { get; private set; }
    public AccountType Type { get; }
    public decimal OpeningBalanceAud { get; }
    public bool IsArchived { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; }
    public string CurrencyCode => Money.CurrencyCode;

    public void Rename(string name) => Name = Guard.Required(name, nameof(Name), 80);

    public void Archive() => IsArchived = true;

    public void Restore() => IsArchived = false;

    /// <summary>
    /// Current balance derived from the opening balance plus every
    /// transaction recorded against this account.
    /// </summary>
    public decimal CalculateBalance(IEnumerable<Transaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        var balance = OpeningBalanceAud;
        foreach (var transaction in transactions)
        {
            if (transaction.AccountId != Id)
                continue;

            balance += transaction.Type == TransactionType.Income
                ? transaction.AmountAud
                : -transaction.AmountAud;
        }

        return Money.RoundToCents(balance);
    }
}
