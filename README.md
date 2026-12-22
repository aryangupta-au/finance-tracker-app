# Finance Tracker

![Finance Tracker banner](assets/banner.svg)

A personal finance tracker built with **C# 12 / .NET 8**, organised as a clean
layered solution: an ASP.NET Core Web API over application services, a
framework-free domain model, and interchangeable repository implementations
(in-memory by default, SQL for PostgreSQL / SQL Server). All amounts are in
**Australian dollars (AUD)**.

It tracks accounts and transactions, watches category budgets and raises
alerts before you overspend, generates recurring transactions (rent, salary,
subscriptions), follows savings goals, and produces a monthly report with a
category breakdown plus a CSV export for spreadsheets.

![Dashboard mockup with fictional demo data](assets/dashboard.svg)

> The dashboard above is an illustrative mockup. Every figure in it — and in
> the built-in seed data — is fictional demo data, not real financial data.

## Features

- **Accounts** — everyday, savings, credit card, cash and investment accounts,
  each with an opening balance; the current balance is derived from its
  transactions. Accounts can be renamed and archived.
- **Transactions** — income and expenses with categories, dates, descriptions
  and notes. Amounts are always positive; the type carries the direction.
  Filtering by date range, account and category.
- **Categories** — separate income/expense categories with optional display
  colours; duplicate names within a type are rejected.
- **Budgets with alerts** — weekly, fortnightly or monthly limits per expense
  category. Progress is calculated for the current window, with a **warning
  alert at 80%** of the limit and an **exceeded alert at 100%**, including a
  plain-English message (for example, “Dining Out budget is at 85%: A$30.00
  remaining.”).
- **Recurring transactions** — weekly, fortnightly, monthly, quarterly or
  yearly templates with an optional end date. One endpoint materialises every
  occurrence that is due into real transactions; it is safe to call repeatedly.
- **Savings goals** — target amount, amount saved, optional target date,
  contributions and withdrawals, automatic completion at the target, and the
  monthly contribution needed to finish on time.
- **Monthly reports** — total income, total expenses, net position, savings
  rate and a per-category breakdown with percentages.
- **CSV export** — RFC 4180-style CSV (proper quoting/escaping) with ISO dates
  and plain numeric AUD amounts, ready for Excel, Numbers or Google Sheets.
- **Validation** — field-by-field error responses (HTTP 400), missing records
  return 404, and domain rules (positive amounts to the cent, category/type
  matching, no future-dated transactions, no spending from archived accounts)
  are enforced in the application and domain layers, not just the API.
- **Repository pattern** — the application layer depends only on repository
  interfaces. Infrastructure provides thread-safe in-memory implementations
  (default, zero setup) and parameterised SQL implementations.
- **Fictional seed data** — the API starts with clearly labelled demo accounts,
  categories, transactions, budgets, goals and recurring items so every
  endpoint returns something useful immediately. Turn it off with
  `FinanceTracker:SeedDemoData=false`.

## Architecture

![Layered architecture diagram](assets/architecture.svg)

```text
finance-tracker-app/
├── FinanceTracker.sln
├── Dockerfile
├── docker-compose.yml
├── assets/                     # Original SVG visuals (banner, architecture, dashboard)
├── database/
│   └── schema.sql              # PostgreSQL schema (SQL Server notes included)
├── src/
│   ├── FinanceTracker.Api/             # ASP.NET Core Web API
│   │   ├── Controllers/                # Accounts, Categories, Transactions,
│   │   │                               # Budgets, SavingsGoals, Recurring, Reports
│   │   ├── Dtos/                       # Request shapes for the HTTP API
│   │   └── Program.cs                  # DI, JSON options, error handling, seeding
│   ├── FinanceTracker.Application/     # Use cases
│   │   ├── Abstractions/               # Repository interfaces
│   │   ├── Services/                   # Account, Transaction, Budget, Goal,
│   │   │                               # Recurring, Report and CSV services
│   │   ├── Reporting/                  # Report and alert models
│   │   └── Validation/                 # Request validation + exceptions
│   ├── FinanceTracker.Domain/          # Framework-free core
│   │   ├── Models/                     # Account, Category, Transaction, Budget,
│   │   │                               # SavingsGoal, RecurringTransaction
│   │   ├── Enums/
│   │   └── Common/                     # Guard clauses, AUD money formatting
│   └── FinanceTracker.Infrastructure/  # Persistence
│       ├── Repositories/               # In-memory + SQL implementations
│       └── Seed/                       # Fictional demo data
└── tests/
    └── FinanceTracker.Tests/           # xUnit tests (domain + services)
```

Dependencies point inwards: the domain has no framework references, the
application layer depends only on the domain and repository interfaces, and
the API and infrastructure layers sit on the outside. That keeps the money
rules testable without a web server or a database.

## Getting started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
- Optional: Docker, if you prefer containers
- Optional: PostgreSQL 14+ (or SQL Server 2019+) for persistent storage

### Run locally

```bash
git clone https://github.com/aryangupta-au/finance-tracker-app.git
cd finance-tracker-app

dotnet build
dotnet run --project src/FinanceTracker.Api
```

The API then listens on the URL printed in the console (by default
`http://localhost:5000` unless configured otherwise). Open `/` for an endpoint
index and `/health` for a health check.

> Honest note: this project was authored in an environment without the .NET
> SDK installed, so it has not been compiled there. It is written as standard
> C# 12 / .NET 8 with matching `.csproj` files and a solution file; the first
> `dotnet build` / `dotnet test` on a machine with the SDK is the real
> verification step.

### Run the tests

```bash
dotnet test
```

The xUnit suite covers domain rules (amount validation, balance maths, goal
completion, recurrence arithmetic) and service behaviour (budget warning and
exceeded alerts, monthly report totals and savings rate, recurring generation
idempotence, CSV escaping, category/type validation) using the in-memory
repositories — no database required.

### Run with Docker

```bash
docker build -t finance-tracker .
docker run --rm -p 8080:8080 finance-tracker
# API: http://localhost:8080/   Health: http://localhost:8080/health
```

Or with Compose, which also starts PostgreSQL and applies
`database/schema.sql` on first initialisation:

```bash
POSTGRES_PASSWORD=choose-a-local-password docker compose up --build
```

The API still uses in-memory storage in this setup; the database is there for
when you wire up the SQL repositories (next section). Do not commit real
credentials — pass them through the environment.

## Using a real database

1. Create the schema:

   ```bash
   psql -d finance_tracker -f database/schema.sql
   ```

   The schema uses `UUID`, `BOOLEAN`, `TIMESTAMPTZ` and `NUMERIC(14, 2)` for
   AUD amounts. Notes at the top of the file cover the small changes needed
   for SQL Server (`UNIQUEIDENTIFIER`, `BIT`, `DATETIME2`). It also includes
   indexes for the report queries, a `monthly_summary` view, and example
   reporting queries (spending by category, balance per account).

2. Add your ADO.NET provider package to the API project (for example
   `Npgsql` for PostgreSQL or `Microsoft.Data.SqlClient` for SQL Server).

3. Implement `IDbConnectionFactory` (in
   `FinanceTracker.Infrastructure/Repositories/SqlRepositories.cs`) so it
   returns connections for your provider, reading the connection string from
   configuration or an environment variable — never hard-code it.

4. In `Program.cs`, register the `Sql*Repository` classes in place of the
   `InMemory*Repository` classes. Nothing else changes: the services and
   controllers only know the repository interfaces.

All SQL is parameterised; user input is never concatenated into queries.

## API reference

Base URL when running locally: `http://localhost:5000` (or `:8080` in Docker).
Request and response bodies are JSON; enums are sent as strings
(`"Income"`, `"Expense"`, `"Monthly"`, …) and dates as `yyyy-MM-dd`.

| Method | Endpoint | Description |
| --- | --- | --- |
| GET | `/health` | Health check |
| GET | `/api/accounts` | List accounts with current balances |
| GET | `/api/accounts/{id}` | One account with its balance |
| POST | `/api/accounts` | Create an account |
| PUT | `/api/accounts/{id}/name` | Rename an account |
| POST | `/api/accounts/{id}/archive` | Archive an account |
| DELETE | `/api/accounts/{id}` | Delete an account |
| GET | `/api/categories` | List categories |
| POST | `/api/categories` | Create a category |
| DELETE | `/api/categories/{id}` | Delete a category |
| GET | `/api/transactions?from=&to=&accountId=&categoryId=` | List/filter transactions |
| GET | `/api/transactions/{id}` | One transaction |
| POST | `/api/transactions` | Create a transaction |
| PUT | `/api/transactions/{id}` | Update amount/date/description/notes |
| DELETE | `/api/transactions/{id}` | Delete a transaction |
| GET | `/api/budgets` | List budgets |
| POST | `/api/budgets` | Create a budget |
| GET | `/api/budgets/progress?onDate=` | Progress for every budget |
| GET | `/api/budgets/alerts?onDate=` | Warning/exceeded budget alerts |
| DELETE | `/api/budgets/{id}` | Delete a budget |
| GET | `/api/savings-goals` | List savings goals |
| GET | `/api/savings-goals/{id}` | One savings goal |
| POST | `/api/savings-goals` | Create a savings goal |
| POST | `/api/savings-goals/{id}/contribute` | Add money to a goal |
| POST | `/api/savings-goals/{id}/withdraw` | Withdraw from a goal |
| DELETE | `/api/savings-goals/{id}` | Delete a goal |
| GET | `/api/recurring-transactions` | List recurring templates |
| POST | `/api/recurring-transactions` | Create a recurring template |
| POST | `/api/recurring-transactions/generate-due?upToDate=` | Generate due transactions |
| POST | `/api/recurring-transactions/{id}/deactivate` | Deactivate a template |
| DELETE | `/api/recurring-transactions/{id}` | Delete a template |
| GET | `/api/reports/monthly?year=&month=` | Monthly report (defaults to current month) |
| GET | `/api/reports/transactions.csv?from=&to=` | Download transactions as CSV |

### Examples

Create an account:

```bash
curl -X POST http://localhost:5000/api/accounts \
  -H "Content-Type: application/json" \
  -d '{"name":"Everyday Account","type":"Everyday","openingBalanceAud":2450.00}'
```

Record an expense (use real IDs returned by the accounts/categories endpoints):

```bash
curl -X POST http://localhost:5000/api/transactions \
  -H "Content-Type: application/json" \
  -d '{
        "accountId": "<account-id>",
        "categoryId": "<groceries-category-id>",
        "type": "Expense",
        "amountAud": 186.40,
        "date": "2026-12-20",
        "description": "Weekly groceries",
        "notes": null
      }'
```

Check budget alerts and the monthly report:

```bash
curl http://localhost:5000/api/budgets/alerts
curl "http://localhost:5000/api/reports/monthly?year=2026&month=12"
curl -o transactions.csv "http://localhost:5000/api/reports/transactions.csv"
```

Validation errors return HTTP 400 with a field map, for example:

```json
{
  "title": "Validation failed",
  "status": 400,
  "errors": {
    "amountAud": ["amountAud must be greater than zero."]
  }
}
```

## Design decisions

- **Money as `decimal`, to the cent.** Floating-point types are never used for
  amounts, and inputs with more than two decimal places are rejected rather
  than silently rounded.
- **Positive amounts plus a type.** Income/expense direction lives in one
  place, which keeps balances, reports and CSV signed amounts consistent.
- **Derived balances.** An account balance is always opening balance plus its
  transactions, so it can never drift from the transaction history.
- **Budget windows anchored to the start date.** Weekly and fortnightly
  budgets roll from their start date; monthly budgets follow the calendar
  month.
- **Recurring generation is idempotent.** Each template advances its next due
  date as occurrences are generated, with a safety cap per run so a dormant
  template cannot flood the ledger.
- **No secrets in source.** Connection strings and passwords come from
  configuration/environment variables; `.gitignore` excludes local settings
  and `.env` files.

## Roadmap ideas

- Authentication and per-user data isolation
- A web or mobile front end consuming this API
- Bank statement import (CSV/OFX) with duplicate detection
- Charts for spending trends across months
- Scheduled recurring generation and budget alert notifications

These are ideas for future work, not implemented features.

## Author

Built by [Aryan Gupta](https://github.com/aryangupta-au) as a portfolio project
demonstrating layered .NET architecture, repository pattern, SQL schema
design, validation, reporting and unit testing.

## Licence

MIT — see [LICENSE](LICENSE).
