using System.Text.Json;
using System.Text.Json.Serialization;
using FinanceTracker.Application.Abstractions;
using FinanceTracker.Application.Services;
using FinanceTracker.Application.Validation;
using FinanceTracker.Infrastructure.Repositories;
using FinanceTracker.Infrastructure.Seed;

var builder = WebApplication.CreateBuilder(args);

// Storage: in-memory by default so the project runs anywhere with no
// database setup. To persist data, register the SQL repositories from
// FinanceTracker.Infrastructure with an IDbConnectionFactory for your
// provider (Npgsql / Microsoft.Data.SqlClient) and apply
// database/schema.sql. Connection strings come from configuration or
// environment variables — never hard-code them.
var store = new InMemoryStore();
builder.Services.AddSingleton(store);
builder.Services.AddSingleton<IAccountRepository, InMemoryAccountRepository>();
builder.Services.AddSingleton<ICategoryRepository, InMemoryCategoryRepository>();
builder.Services.AddSingleton<ITransactionRepository, InMemoryTransactionRepository>();
builder.Services.AddSingleton<IBudgetRepository, InMemoryBudgetRepository>();
builder.Services.AddSingleton<ISavingsGoalRepository, InMemorySavingsGoalRepository>();
builder.Services.AddSingleton<IRecurringTransactionRepository, InMemoryRecurringTransactionRepository>();

builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<BudgetService>();
builder.Services.AddScoped<SavingsGoalService>();
builder.Services.AddScoped<RecurringTransactionService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<CsvExportService>();

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

var app = builder.Build();

// Consistent error shape: validation problems return 400 with a field
// map, missing records return 404, anything else is a plain 500 with
// no internal detail leaked to the client.
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (ValidationException ex)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new
        {
            title = "Validation failed",
            status = 400,
            errors = ex.Errors
        });
    }
    catch (NotFoundException ex)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsJsonAsync(new
        {
            title = ex.Message,
            status = 404
        });
    }
    catch (InvalidOperationException ex)
    {
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await context.Response.WriteAsJsonAsync(new
        {
            title = ex.Message,
            status = 409
        });
    }
});

app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok", currency = "AUD" }));

app.MapGet("/", () => Results.Ok(new
{
    name = "Finance Tracker API",
    currency = "AUD",
    endpoints = new[]
    {
        "GET    /api/accounts",
        "POST   /api/accounts",
        "GET    /api/categories",
        "POST   /api/categories",
        "GET    /api/transactions?from=&to=&accountId=&categoryId=",
        "POST   /api/transactions",
        "GET    /api/budgets",
        "GET    /api/budgets/progress",
        "GET    /api/budgets/alerts",
        "GET    /api/savings-goals",
        "POST   /api/savings-goals/{id}/contribute",
        "GET    /api/recurring-transactions",
        "POST   /api/recurring-transactions/generate-due",
        "GET    /api/reports/monthly?year=&month=",
        "GET    /api/reports/transactions.csv?from=&to="
    }
}));

var seedDemoData = builder.Configuration.GetValue("FinanceTracker:SeedDemoData", true);
if (seedDemoData)
{
    // Fictional demo data only — see SeedData for details.
    await SeedData.SeedInMemoryAsync(store);
}

app.Run();

// Exposed so integration tests can use WebApplicationFactory<Program>
// if they are added later.
public partial class Program
{
}
