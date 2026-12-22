using FinanceTracker.Application.Abstractions;
using FinanceTracker.Application.Validation;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Application.Services;

public sealed record AccountSummary(
    Guid Id,
    string Name,
    AccountType Type,
    string CurrencyCode,
    decimal OpeningBalanceAud,
    decimal CurrentBalanceAud,
    bool IsArchived);

public sealed class AccountService
{
    private readonly IAccountRepository _accounts;
    private readonly ITransactionRepository _transactions;

    public AccountService(IAccountRepository accounts, ITransactionRepository transactions)
    {
        _accounts = accounts;
        _transactions = transactions;
    }

    public async Task<IReadOnlyList<AccountSummary>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var accounts = await _accounts.ListAsync(cancellationToken);
        var transactions = await _transactions.ListAsync(cancellationToken: cancellationToken);
        return accounts.Select(a => ToSummary(a, transactions)).ToList();
    }

    public async Task<AccountSummary> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var account = await RequireAsync(id, cancellationToken);
        var transactions = await _transactions.ListAsync(
            accountId: id, cancellationToken: cancellationToken);
        return ToSummary(account, transactions);
    }

    public async Task<AccountSummary> CreateAsync(
        string name,
        AccountType type,
        decimal openingBalanceAud,
        CancellationToken cancellationToken = default)
    {
        new RequestValidator()
            .Required(name, "name")
            .MaxLength(name, "name", 80)
            .NonNegative(openingBalanceAud, "openingBalanceAud")
            .MoneyToTheCent(openingBalanceAud, "openingBalanceAud")
            .ThrowIfInvalid();

        var account = new Account(Guid.NewGuid(), name, type, openingBalanceAud);
        await _accounts.AddAsync(account, cancellationToken);
        return ToSummary(account, Array.Empty<Transaction>());
    }

    public async Task<AccountSummary> RenameAsync(
        Guid id, string name, CancellationToken cancellationToken = default)
    {
        new RequestValidator()
            .Required(name, "name")
            .MaxLength(name, "name", 80)
            .ThrowIfInvalid();

        var account = await RequireAsync(id, cancellationToken);
        account.Rename(name);
        await _accounts.UpdateAsync(account, cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var account = await RequireAsync(id, cancellationToken);
        account.Archive();
        await _accounts.UpdateAsync(account, cancellationToken);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _accounts.DeleteAsync(id, cancellationToken);

    private async Task<Account> RequireAsync(Guid id, CancellationToken cancellationToken) =>
        await _accounts.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("Account", id);

    private static AccountSummary ToSummary(Account account, IEnumerable<Transaction> transactions) =>
        new(
            account.Id,
            account.Name,
            account.Type,
            account.CurrencyCode,
            account.OpeningBalanceAud,
            account.CalculateBalance(transactions),
            account.IsArchived);
}
