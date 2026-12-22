using System.Globalization;
using System.Text;
using FinanceTracker.Application.Abstractions;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Application.Services;

/// <summary>
/// Exports transactions as RFC 4180-style CSV that opens cleanly in
/// Excel, Numbers and Google Sheets. Dates use ISO format and amounts
/// are plain numbers so spreadsheet formulas work without cleanup.
/// </summary>
public sealed class CsvExportService
{
    private readonly ITransactionRepository _transactions;
    private readonly IAccountRepository _accounts;
    private readonly ICategoryRepository _categories;

    public CsvExportService(
        ITransactionRepository transactions,
        IAccountRepository accounts,
        ICategoryRepository categories)
    {
        _transactions = transactions;
        _accounts = accounts;
        _categories = categories;
    }

    public async Task<string> ExportTransactionsAsync(
        DateOnly? from = null,
        DateOnly? to = null,
        CancellationToken cancellationToken = default)
    {
        var transactions = await _transactions.ListAsync(
            from, to, cancellationToken: cancellationToken);
        var accounts = (await _accounts.ListAsync(cancellationToken))
            .ToDictionary(a => a.Id, a => a.Name);
        var categories = (await _categories.ListAsync(cancellationToken))
            .ToDictionary(c => c.Id, c => c.Name);

        return BuildCsv(transactions, accounts, categories);
    }

    public static string BuildCsv(
        IEnumerable<Transaction> transactions,
        IReadOnlyDictionary<Guid, string> accountNames,
        IReadOnlyDictionary<Guid, string> categoryNames)
    {
        var builder = new StringBuilder();
        builder.AppendLine(
            "Date,Description,Account,Category,Type,Amount (AUD),Signed Amount (AUD),Notes");

        foreach (var transaction in transactions.OrderBy(t => t.Date).ThenBy(t => t.Description))
        {
            builder.AppendLine(string.Join(",",
                Escape(transaction.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                Escape(transaction.Description),
                Escape(accountNames.GetValueOrDefault(transaction.AccountId, string.Empty)),
                Escape(categoryNames.GetValueOrDefault(transaction.CategoryId, string.Empty)),
                Escape(transaction.Type.ToString()),
                transaction.AmountAud.ToString("0.00", CultureInfo.InvariantCulture),
                transaction.SignedAmountAud.ToString("0.00", CultureInfo.InvariantCulture),
                Escape(transaction.Notes ?? string.Empty)));
        }

        return builder.ToString();
    }

    /// <summary>Quotes a field when it contains a comma, quote or newline.</summary>
    public static string Escape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r'))
            return "\"" + value.Replace("\"", "\"\"") + "\"";

        return value;
    }
}
