using System.Data;
using System.Data.Common;
using FinanceTracker.Application.Abstractions;
using FinanceTracker.Domain.Enums;
using FinanceTracker.Domain.Models;

namespace FinanceTracker.Infrastructure.Repositories;

/// <summary>
/// Creates database connections for the SQL repositories. Supply an
/// implementation backed by your ADO.NET provider of choice, for example
/// Npgsql for PostgreSQL or Microsoft.Data.SqlClient for SQL Server.
/// Connection strings belong in configuration / environment variables,
/// never in source code.
/// </summary>
public interface IDbConnectionFactory
{
    DbConnection CreateConnection();
}

/// <summary>Shared ADO.NET helpers for the SQL repository implementations.</summary>
internal static class SqlHelpers
{
    public static DbParameter Parameter(DbCommand command, string name, object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
        return parameter;
    }

    public static async Task<int> ExecuteAsync(
        IDbConnectionFactory factory,
        string sql,
        Action<DbCommand> bind,
        CancellationToken cancellationToken)
    {
        await using var connection = factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        bind(command);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static Guid Guid(DbDataReader reader, string column) =>
        reader.GetGuid(reader.GetOrdinal(column));

    public static Guid? NullableGuid(DbDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetGuid(ordinal);
    }

    public static string Text(DbDataReader reader, string column) =>
        reader.GetString(reader.GetOrdinal(column));

    public static string? NullableText(DbDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
    }

    public static decimal Decimal(DbDataReader reader, string column) =>
        reader.GetDecimal(reader.GetOrdinal(column));

    public static bool Boolean(DbDataReader reader, string column) =>
        reader.GetBoolean(reader.GetOrdinal(column));

    public static DateOnly Date(DbDataReader reader, string column)
    {
        var value = reader.GetValue(reader.GetOrdinal(column));
        return value switch
        {
            DateOnly dateOnly => dateOnly,
            DateTime dateTime => DateOnly.FromDateTime(dateTime),
            _ => DateOnly.Parse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!)
        };
    }

    public static DateOnly? NullableDate(DbDataReader reader, string column)
    {
        var ordinal = reader.GetOrdinal(column);
        return reader.IsDBNull(ordinal) ? null : Date(reader, column);
    }

    public static DateTimeOffset Timestamp(DbDataReader reader, string column)
    {
        var value = reader.GetValue(reader.GetOrdinal(column));
        return value switch
        {
            DateTimeOffset offset => offset,
            DateTime dateTime => new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc)),
            _ => DateTimeOffset.Parse(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)!)
        };
    }

    public static TEnum Enum<TEnum>(DbDataReader reader, string column)
        where TEnum : struct, Enum =>
        System.Enum.Parse<TEnum>(Text(reader, column), ignoreCase: true);
}

/// <summary>
/// SQL implementation of <see cref="IAccountRepository"/> against the
/// schema in <c>database/schema.sql</c>. Parameterised queries only;
/// no string-concatenated user input.
/// </summary>
public sealed class SqlAccountRepository : IAccountRepository
{
    private readonly IDbConnectionFactory _factory;
    public SqlAccountRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<Account>> ListAsync(CancellationToken cancellationToken = default)
    {
        var accounts = new List<Account>();
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, name, type, opening_balance_aud, is_archived, created_at_utc " +
            "FROM accounts ORDER BY name";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            accounts.Add(Map(reader));
        return accounts;
    }

    public async Task<Account?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, name, type, opening_balance_aud, is_archived, created_at_utc " +
            "FROM accounts WHERE id = @id";
        SqlHelpers.Parameter(command, "@id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public Task AddAsync(Account account, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "INSERT INTO accounts (id, name, type, opening_balance_aud, is_archived, created_at_utc) " +
            "VALUES (@id, @name, @type, @opening, @archived, @created)",
            command =>
            {
                SqlHelpers.Parameter(command, "@id", account.Id);
                SqlHelpers.Parameter(command, "@name", account.Name);
                SqlHelpers.Parameter(command, "@type", account.Type.ToString());
                SqlHelpers.Parameter(command, "@opening", account.OpeningBalanceAud);
                SqlHelpers.Parameter(command, "@archived", account.IsArchived);
                SqlHelpers.Parameter(command, "@created", account.CreatedAtUtc.UtcDateTime);
            },
            cancellationToken);

    public Task UpdateAsync(Account account, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "UPDATE accounts SET name = @name, is_archived = @archived WHERE id = @id",
            command =>
            {
                SqlHelpers.Parameter(command, "@id", account.Id);
                SqlHelpers.Parameter(command, "@name", account.Name);
                SqlHelpers.Parameter(command, "@archived", account.IsArchived);
            },
            cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SqlHelpers.ExecuteAsync(_factory,
            "DELETE FROM accounts WHERE id = @id",
            command => SqlHelpers.Parameter(command, "@id", id),
            cancellationToken) > 0;

    private static Account Map(DbDataReader reader) => new(
        SqlHelpers.Guid(reader, "id"),
        SqlHelpers.Text(reader, "name"),
        SqlHelpers.Enum<AccountType>(reader, "type"),
        SqlHelpers.Decimal(reader, "opening_balance_aud"),
        SqlHelpers.Boolean(reader, "is_archived"),
        SqlHelpers.Timestamp(reader, "created_at_utc"));
}

public sealed class SqlCategoryRepository : ICategoryRepository
{
    private readonly IDbConnectionFactory _factory;
    public SqlCategoryRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default)
    {
        var categories = new List<Category>();
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, type, colour_hex FROM categories ORDER BY type, name";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            categories.Add(Map(reader));
        return categories;
    }

    public async Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, type, colour_hex FROM categories WHERE id = @id";
        SqlHelpers.Parameter(command, "@id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public Task AddAsync(Category category, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "INSERT INTO categories (id, name, type, colour_hex) VALUES (@id, @name, @type, @colour)",
            command =>
            {
                SqlHelpers.Parameter(command, "@id", category.Id);
                SqlHelpers.Parameter(command, "@name", category.Name);
                SqlHelpers.Parameter(command, "@type", category.Type.ToString());
                SqlHelpers.Parameter(command, "@colour", category.ColourHex);
            },
            cancellationToken);

    public Task UpdateAsync(Category category, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "UPDATE categories SET name = @name, colour_hex = @colour WHERE id = @id",
            command =>
            {
                SqlHelpers.Parameter(command, "@id", category.Id);
                SqlHelpers.Parameter(command, "@name", category.Name);
                SqlHelpers.Parameter(command, "@colour", category.ColourHex);
            },
            cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SqlHelpers.ExecuteAsync(_factory,
            "DELETE FROM categories WHERE id = @id",
            command => SqlHelpers.Parameter(command, "@id", id),
            cancellationToken) > 0;

    private static Category Map(DbDataReader reader) => new(
        SqlHelpers.Guid(reader, "id"),
        SqlHelpers.Text(reader, "name"),
        SqlHelpers.Enum<TransactionType>(reader, "type"),
        SqlHelpers.NullableText(reader, "colour_hex"));
}

public sealed class SqlTransactionRepository : ITransactionRepository
{
    private const string Columns =
        "id, account_id, category_id, type, amount_aud, date, description, notes, " +
        "recurring_transaction_id, created_at_utc";

    private readonly IDbConnectionFactory _factory;
    public SqlTransactionRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<Transaction>> ListAsync(
        DateOnly? from = null,
        DateOnly? to = null,
        Guid? accountId = null,
        Guid? categoryId = null,
        CancellationToken cancellationToken = default)
    {
        var transactions = new List<Transaction>();
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        // Build the WHERE clause from the filters actually supplied so
        // no null parameters are sent (some providers cannot infer a
        // type for a null parameter with no column context).
        var conditions = new List<string>();
        if (from is not null)
        {
            conditions.Add("date >= @from");
            SqlHelpers.Parameter(command, "@from", from.Value.ToDateTime(TimeOnly.MinValue));
        }

        if (to is not null)
        {
            conditions.Add("date <= @to");
            SqlHelpers.Parameter(command, "@to", to.Value.ToDateTime(TimeOnly.MinValue));
        }

        if (accountId is not null)
        {
            conditions.Add("account_id = @accountId");
            SqlHelpers.Parameter(command, "@accountId", accountId.Value);
        }

        if (categoryId is not null)
        {
            conditions.Add("category_id = @categoryId");
            SqlHelpers.Parameter(command, "@categoryId", categoryId.Value);
        }

        var where = conditions.Count == 0
            ? string.Empty
            : " WHERE " + string.Join(" AND ", conditions);
        command.CommandText =
            $"SELECT {Columns} FROM transactions{where} ORDER BY date DESC, description";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            transactions.Add(Map(reader));
        return transactions;
    }

    public async Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM transactions WHERE id = @id";
        SqlHelpers.Parameter(command, "@id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public Task AddAsync(Transaction transaction, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "INSERT INTO transactions (id, account_id, category_id, type, amount_aud, date, " +
            "description, notes, recurring_transaction_id, created_at_utc) VALUES " +
            "(@id, @accountId, @categoryId, @type, @amount, @date, @description, @notes, @recurringId, @created)",
            command => Bind(command, transaction),
            cancellationToken);

    public Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "UPDATE transactions SET amount_aud = @amount, date = @date, " +
            "description = @description, notes = @notes WHERE id = @id",
            command =>
            {
                SqlHelpers.Parameter(command, "@id", transaction.Id);
                SqlHelpers.Parameter(command, "@amount", transaction.AmountAud);
                SqlHelpers.Parameter(command, "@date", transaction.Date.ToDateTime(TimeOnly.MinValue));
                SqlHelpers.Parameter(command, "@description", transaction.Description);
                SqlHelpers.Parameter(command, "@notes", transaction.Notes);
            },
            cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SqlHelpers.ExecuteAsync(_factory,
            "DELETE FROM transactions WHERE id = @id",
            command => SqlHelpers.Parameter(command, "@id", id),
            cancellationToken) > 0;

    private static void Bind(DbCommand command, Transaction transaction)
    {
        SqlHelpers.Parameter(command, "@id", transaction.Id);
        SqlHelpers.Parameter(command, "@accountId", transaction.AccountId);
        SqlHelpers.Parameter(command, "@categoryId", transaction.CategoryId);
        SqlHelpers.Parameter(command, "@type", transaction.Type.ToString());
        SqlHelpers.Parameter(command, "@amount", transaction.AmountAud);
        SqlHelpers.Parameter(command, "@date", transaction.Date.ToDateTime(TimeOnly.MinValue));
        SqlHelpers.Parameter(command, "@description", transaction.Description);
        SqlHelpers.Parameter(command, "@notes", transaction.Notes);
        SqlHelpers.Parameter(command, "@recurringId", transaction.RecurringTransactionId);
        SqlHelpers.Parameter(command, "@created", transaction.CreatedAtUtc.UtcDateTime);
    }

    private static Transaction Map(DbDataReader reader) => new(
        SqlHelpers.Guid(reader, "id"),
        SqlHelpers.Guid(reader, "account_id"),
        SqlHelpers.Guid(reader, "category_id"),
        SqlHelpers.Enum<TransactionType>(reader, "type"),
        SqlHelpers.Decimal(reader, "amount_aud"),
        SqlHelpers.Date(reader, "date"),
        SqlHelpers.Text(reader, "description"),
        SqlHelpers.NullableText(reader, "notes"),
        SqlHelpers.NullableGuid(reader, "recurring_transaction_id"),
        SqlHelpers.Timestamp(reader, "created_at_utc"));
}

public sealed class SqlBudgetRepository : IBudgetRepository
{
    private readonly IDbConnectionFactory _factory;
    public SqlBudgetRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<Budget>> ListAsync(CancellationToken cancellationToken = default)
    {
        var budgets = new List<Budget>();
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, category_id, limit_aud, period, start_date FROM budgets";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            budgets.Add(Map(reader));
        return budgets;
    }

    public async Task<Budget?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, category_id, limit_aud, period, start_date FROM budgets WHERE id = @id";
        SqlHelpers.Parameter(command, "@id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public Task AddAsync(Budget budget, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "INSERT INTO budgets (id, category_id, limit_aud, period, start_date) " +
            "VALUES (@id, @categoryId, @limit, @period, @startDate)",
            command =>
            {
                SqlHelpers.Parameter(command, "@id", budget.Id);
                SqlHelpers.Parameter(command, "@categoryId", budget.CategoryId);
                SqlHelpers.Parameter(command, "@limit", budget.LimitAud);
                SqlHelpers.Parameter(command, "@period", budget.Period.ToString());
                SqlHelpers.Parameter(command, "@startDate", budget.StartDate.ToDateTime(TimeOnly.MinValue));
            },
            cancellationToken);

    public Task UpdateAsync(Budget budget, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "UPDATE budgets SET limit_aud = @limit WHERE id = @id",
            command =>
            {
                SqlHelpers.Parameter(command, "@id", budget.Id);
                SqlHelpers.Parameter(command, "@limit", budget.LimitAud);
            },
            cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SqlHelpers.ExecuteAsync(_factory,
            "DELETE FROM budgets WHERE id = @id",
            command => SqlHelpers.Parameter(command, "@id", id),
            cancellationToken) > 0;

    private static Budget Map(DbDataReader reader) => new(
        SqlHelpers.Guid(reader, "id"),
        SqlHelpers.Guid(reader, "category_id"),
        SqlHelpers.Decimal(reader, "limit_aud"),
        SqlHelpers.Enum<BudgetPeriod>(reader, "period"),
        SqlHelpers.Date(reader, "start_date"));
}

public sealed class SqlSavingsGoalRepository : ISavingsGoalRepository
{
    private readonly IDbConnectionFactory _factory;
    public SqlSavingsGoalRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<SavingsGoal>> ListAsync(CancellationToken cancellationToken = default)
    {
        var goals = new List<SavingsGoal>();
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, name, target_amount_aud, saved_amount_aud, target_date, status " +
            "FROM savings_goals ORDER BY name";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            goals.Add(Map(reader));
        return goals;
    }

    public async Task<SavingsGoal?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT id, name, target_amount_aud, saved_amount_aud, target_date, status " +
            "FROM savings_goals WHERE id = @id";
        SqlHelpers.Parameter(command, "@id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public Task AddAsync(SavingsGoal goal, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "INSERT INTO savings_goals (id, name, target_amount_aud, saved_amount_aud, target_date, status) " +
            "VALUES (@id, @name, @target, @saved, @targetDate, @status)",
            command => Bind(command, goal),
            cancellationToken);

    public Task UpdateAsync(SavingsGoal goal, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "UPDATE savings_goals SET name = @name, target_amount_aud = @target, " +
            "saved_amount_aud = @saved, target_date = @targetDate, status = @status WHERE id = @id",
            command => Bind(command, goal),
            cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SqlHelpers.ExecuteAsync(_factory,
            "DELETE FROM savings_goals WHERE id = @id",
            command => SqlHelpers.Parameter(command, "@id", id),
            cancellationToken) > 0;

    private static void Bind(DbCommand command, SavingsGoal goal)
    {
        SqlHelpers.Parameter(command, "@id", goal.Id);
        SqlHelpers.Parameter(command, "@name", goal.Name);
        SqlHelpers.Parameter(command, "@target", goal.TargetAmountAud);
        SqlHelpers.Parameter(command, "@saved", goal.SavedAmountAud);
        SqlHelpers.Parameter(command, "@targetDate", goal.TargetDate?.ToDateTime(TimeOnly.MinValue));
        SqlHelpers.Parameter(command, "@status", goal.Status.ToString());
    }

    private static SavingsGoal Map(DbDataReader reader) => new(
        SqlHelpers.Guid(reader, "id"),
        SqlHelpers.Text(reader, "name"),
        SqlHelpers.Decimal(reader, "target_amount_aud"),
        SqlHelpers.Decimal(reader, "saved_amount_aud"),
        SqlHelpers.NullableDate(reader, "target_date"),
        SqlHelpers.Enum<SavingsGoalStatus>(reader, "status"));
}

public sealed class SqlRecurringTransactionRepository : IRecurringTransactionRepository
{
    private const string Columns =
        "id, account_id, category_id, type, amount_aud, description, frequency, " +
        "next_due_date, end_date, is_active";

    private readonly IDbConnectionFactory _factory;
    public SqlRecurringTransactionRepository(IDbConnectionFactory factory) => _factory = factory;

    public async Task<IReadOnlyList<RecurringTransaction>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var items = new List<RecurringTransaction>();
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM recurring_transactions ORDER BY next_due_date";
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            items.Add(Map(reader));
        return items;
    }

    public async Task<RecurringTransaction?> GetByIdAsync(
        Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = _factory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = $"SELECT {Columns} FROM recurring_transactions WHERE id = @id";
        SqlHelpers.Parameter(command, "@id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public Task AddAsync(RecurringTransaction recurring, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "INSERT INTO recurring_transactions (id, account_id, category_id, type, amount_aud, " +
            "description, frequency, next_due_date, end_date, is_active) VALUES " +
            "(@id, @accountId, @categoryId, @type, @amount, @description, @frequency, @nextDue, @endDate, @active)",
            command => Bind(command, recurring),
            cancellationToken);

    public Task UpdateAsync(RecurringTransaction recurring, CancellationToken cancellationToken = default) =>
        SqlHelpers.ExecuteAsync(_factory,
            "UPDATE recurring_transactions SET amount_aud = @amount, description = @description, " +
            "next_due_date = @nextDue, is_active = @active WHERE id = @id",
            command =>
            {
                SqlHelpers.Parameter(command, "@id", recurring.Id);
                SqlHelpers.Parameter(command, "@amount", recurring.AmountAud);
                SqlHelpers.Parameter(command, "@description", recurring.Description);
                SqlHelpers.Parameter(command, "@nextDue", recurring.NextDueDate.ToDateTime(TimeOnly.MinValue));
                SqlHelpers.Parameter(command, "@active", recurring.IsActive);
            },
            cancellationToken);

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await SqlHelpers.ExecuteAsync(_factory,
            "DELETE FROM recurring_transactions WHERE id = @id",
            command => SqlHelpers.Parameter(command, "@id", id),
            cancellationToken) > 0;

    private static void Bind(DbCommand command, RecurringTransaction recurring)
    {
        SqlHelpers.Parameter(command, "@id", recurring.Id);
        SqlHelpers.Parameter(command, "@accountId", recurring.AccountId);
        SqlHelpers.Parameter(command, "@categoryId", recurring.CategoryId);
        SqlHelpers.Parameter(command, "@type", recurring.Type.ToString());
        SqlHelpers.Parameter(command, "@amount", recurring.AmountAud);
        SqlHelpers.Parameter(command, "@description", recurring.Description);
        SqlHelpers.Parameter(command, "@frequency", recurring.Frequency.ToString());
        SqlHelpers.Parameter(command, "@nextDue", recurring.NextDueDate.ToDateTime(TimeOnly.MinValue));
        SqlHelpers.Parameter(command, "@endDate", recurring.EndDate?.ToDateTime(TimeOnly.MinValue));
        SqlHelpers.Parameter(command, "@active", recurring.IsActive);
    }

    private static RecurringTransaction Map(DbDataReader reader) => new(
        SqlHelpers.Guid(reader, "id"),
        SqlHelpers.Guid(reader, "account_id"),
        SqlHelpers.Guid(reader, "category_id"),
        SqlHelpers.Enum<TransactionType>(reader, "type"),
        SqlHelpers.Decimal(reader, "amount_aud"),
        SqlHelpers.Text(reader, "description"),
        SqlHelpers.Enum<RecurrenceFrequency>(reader, "frequency"),
        SqlHelpers.Date(reader, "next_due_date"),
        SqlHelpers.NullableDate(reader, "end_date"),
        SqlHelpers.Boolean(reader, "is_active"));
}
