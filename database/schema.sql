-- Finance Tracker database schema
-- Compatible with PostgreSQL 14+ and, with the notes below, SQL Server 2019+.
--
-- PostgreSQL: run as-is, e.g.  psql -d finance_tracker -f schema.sql
-- SQL Server: replace UUID with UNIQUEIDENTIFIER, BOOLEAN with BIT,
--             TIMESTAMPTZ with DATETIME2, and TEXT checks remain valid.
--
-- All money columns are AUD, stored to the cent as NUMERIC(14, 2).
-- Amounts are always positive; the `type` column carries direction.

CREATE TABLE accounts (
    id                  UUID PRIMARY KEY,
    name                VARCHAR(80)  NOT NULL,
    type                VARCHAR(20)  NOT NULL
                        CHECK (type IN ('Everyday', 'Savings', 'CreditCard', 'Cash', 'Investment')),
    opening_balance_aud NUMERIC(14, 2) NOT NULL DEFAULT 0
                        CHECK (opening_balance_aud >= 0),
    is_archived         BOOLEAN      NOT NULL DEFAULT FALSE,
    created_at_utc      TIMESTAMPTZ  NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE categories (
    id         UUID PRIMARY KEY,
    name       VARCHAR(60) NOT NULL,
    type       VARCHAR(10) NOT NULL CHECK (type IN ('Income', 'Expense')),
    colour_hex VARCHAR(7)  NULL
               CHECK (colour_hex IS NULL OR colour_hex LIKE '#______'),
    CONSTRAINT uq_categories_name_type UNIQUE (name, type)
);

CREATE TABLE recurring_transactions (
    id             UUID PRIMARY KEY,
    account_id     UUID NOT NULL REFERENCES accounts (id),
    category_id    UUID NOT NULL REFERENCES categories (id),
    type           VARCHAR(10) NOT NULL CHECK (type IN ('Income', 'Expense')),
    amount_aud     NUMERIC(14, 2) NOT NULL CHECK (amount_aud > 0),
    description    VARCHAR(160) NOT NULL,
    frequency      VARCHAR(20) NOT NULL
                   CHECK (frequency IN ('Weekly', 'Fortnightly', 'Monthly', 'Quarterly', 'Yearly')),
    next_due_date  DATE NOT NULL,
    end_date       DATE NULL CHECK (end_date IS NULL OR end_date >= next_due_date),
    is_active      BOOLEAN NOT NULL DEFAULT TRUE
);

CREATE TABLE transactions (
    id                       UUID PRIMARY KEY,
    account_id               UUID NOT NULL REFERENCES accounts (id),
    category_id              UUID NOT NULL REFERENCES categories (id),
    type                     VARCHAR(10) NOT NULL CHECK (type IN ('Income', 'Expense')),
    amount_aud               NUMERIC(14, 2) NOT NULL CHECK (amount_aud > 0),
    date                     DATE NOT NULL,
    description              VARCHAR(160) NOT NULL,
    notes                    TEXT NULL,
    recurring_transaction_id UUID NULL REFERENCES recurring_transactions (id),
    created_at_utc           TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE budgets (
    id          UUID PRIMARY KEY,
    category_id UUID NOT NULL REFERENCES categories (id),
    limit_aud   NUMERIC(14, 2) NOT NULL CHECK (limit_aud > 0),
    period      VARCHAR(20) NOT NULL
                CHECK (period IN ('Weekly', 'Fortnightly', 'Monthly')),
    start_date  DATE NOT NULL,
    CONSTRAINT uq_budgets_category_period UNIQUE (category_id, period)
);

CREATE TABLE savings_goals (
    id                UUID PRIMARY KEY,
    name              VARCHAR(80) NOT NULL,
    target_amount_aud NUMERIC(14, 2) NOT NULL CHECK (target_amount_aud > 0),
    saved_amount_aud  NUMERIC(14, 2) NOT NULL DEFAULT 0 CHECK (saved_amount_aud >= 0),
    target_date       DATE NULL,
    status            VARCHAR(20) NOT NULL DEFAULT 'Active'
                      CHECK (status IN ('Active', 'Completed', 'Paused'))
);

-- Indexes for the queries the application actually runs:
-- monthly reports and lists filter by date, account and category.
CREATE INDEX ix_transactions_date ON transactions (date);
CREATE INDEX ix_transactions_account_date ON transactions (account_id, date);
CREATE INDEX ix_transactions_category_date ON transactions (category_id, date);
CREATE INDEX ix_recurring_next_due ON recurring_transactions (next_due_date)
    WHERE is_active = TRUE;

-- Monthly summary view: income, expenses and net per calendar month.
-- (PostgreSQL syntax; SQL Server equivalent uses DATEFROMPARTS/YEAR/MONTH.)
CREATE VIEW monthly_summary AS
SELECT
    EXTRACT(YEAR FROM date)::int  AS year,
    EXTRACT(MONTH FROM date)::int AS month,
    SUM(CASE WHEN type = 'Income'  THEN amount_aud ELSE 0 END) AS total_income_aud,
    SUM(CASE WHEN type = 'Expense' THEN amount_aud ELSE 0 END) AS total_expenses_aud,
    SUM(CASE WHEN type = 'Income'  THEN amount_aud ELSE -amount_aud END) AS net_aud,
    COUNT(*) AS transaction_count
FROM transactions
GROUP BY EXTRACT(YEAR FROM date), EXTRACT(MONTH FROM date);

-- Example reporting queries -------------------------------------------------

-- Spending by category for a given month (replace the dates as needed):
-- SELECT c.name, SUM(t.amount_aud) AS total_aud, COUNT(*) AS entries
-- FROM transactions t
-- JOIN categories c ON c.id = t.category_id
-- WHERE t.type = 'Expense'
--   AND t.date >= DATE '2026-12-01' AND t.date < DATE '2027-01-01'
-- GROUP BY c.name
-- ORDER BY total_aud DESC;

-- Current balance per account (opening balance plus signed transactions):
-- SELECT a.name,
--        a.opening_balance_aud
--          + COALESCE(SUM(CASE WHEN t.type = 'Income'
--                              THEN t.amount_aud ELSE -t.amount_aud END), 0)
--          AS current_balance_aud
-- FROM accounts a
-- LEFT JOIN transactions t ON t.account_id = a.id
-- GROUP BY a.id, a.name, a.opening_balance_aud
-- ORDER BY a.name;
