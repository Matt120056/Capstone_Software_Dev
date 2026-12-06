# 1. Requirements — Personal Finance Management System

**Option A** · STY1991 Software Engineering Concepts · Fall 2026
**Team:** Matt Pheaton, Priscilla Olohi Eke, Elizabeth Mueni Busy

## 1.1 Problem statement

A user wants to understand their income, spending and budgets **without exposing real financial records**. The system is a local C# console application that manages synthetic transactions and category budgets, analyses them with LINQ, and saves everything to a local JSON file.

## 1.2 User stories and acceptance criteria

Each acceptance criterion (AC) is linked to the test case(s) that verify it (see [03-Testing.md](03-Testing.md)).

### US1 — Add a transaction
**As a** user **I want** to record an income or expense **so that** my financial activity is tracked.

| AC | Acceptance criterion | Verified by |
|---|---|---|
| 1.1 | I can enter ID, date, type, category, amount and description; the next free ID is suggested. | T01, T02, transcript 1 |
| 1.2 | Amounts ≤ 0, > $1,000,000 or with more than 2 decimals are rejected with a clear message (BR1). | T11, T17 |
| 1.3 | A duplicate ID is rejected (BR2). | T22 |
| 1.4 | Impossible, badly formatted or future dates are rejected (BR3). | T13, T18 |
| 1.5 | Unsupported categories, or categories that don't match the type, are rejected (BR4). | T12 |
| 1.6 | Bad input re-prompts only the field that was wrong; a blank line cancels. | transcript 1 |

### US2 — List transactions
**As a** user **I want** to list all my transactions in a chosen order **so that** I can review my activity.

| AC | Acceptance criterion | Verified by |
|---|---|---|
| 2.1 | Every transaction shows ID, date, type, category, amount and description. | transcript 1 |
| 2.2 | I can sort by date (oldest/newest) or amount (low→high / high→low). | T06 |
| 2.3 | An empty list shows "No transactions to display." | T24, transcript 2 (E) |

### US3 — Search and filter
**As a** user **I want** to filter by keyword, category, type and date range **so that** I can find specific records.

| AC | Acceptance criterion | Verified by |
|---|---|---|
| 3.1 | Any combination of criteria can be used; blank criteria are ignored. | T05 |
| 3.2 | Category matching ignores case. | T05 |
| 3.3 | No matches shows a message; matches show their income/expense/net subtotal. | T25, transcript 1 |

### US4 — Edit and delete
**As a** user **I want** to correct or remove transactions **so that** my records stay accurate.

| AC | Acceptance criterion | Verified by |
|---|---|---|
| 4.1 | Editing shows current values; pressing Enter keeps a value. | T07, transcript 1 |
| 4.2 | Edited values follow the same rules as new ones; an invalid edit changes nothing. | T15 |
| 4.3 | Deleting asks for confirmation. | transcript 1 |
| 4.4 | The most recent deletions can be undone (newest first). | T08 |

### US5 — Budgets and alerts
**As a** user **I want** to set monthly category budgets and see spending against them **so that** I know when I overspend.

| AC | Acceptance criterion | Verified by |
|---|---|---|
| 5.1 | I can set, update and remove a budget for any expense category (BR6). | T16, transcript 1 |
| 5.2 | For a chosen month I see limit, spent, remaining, % used and status. | T09 |
| 5.3 | Spending above the limit is flagged **OVER BUDGET**; ≥ 90% is "Near limit". | T09, T20 |
| 5.4 | Adding/editing an expense that pushes a category over budget shows an alert immediately. | transcript 1 |
| 5.5 | Only expenses in that calendar month count (BR7). | T21 |

### US6 — Financial summary
**As a** user **I want** totals for income, expenses and net balance, overall or per month, **so that** I understand my position.

| AC | Acceptance criterion | Verified by |
|---|---|---|
| 6.1 | Summary shows count, total income, total expenses, net balance, average and largest expense. | T03 |
| 6.2 | Expenses are grouped by category with count, total and % share. | T04 |
| 6.3 | A month with no data shows a message instead of zeros or a crash. | T24, transcript 2 (E) |

### US7 — Save and restore
**As a** user **I want** my data saved and reloaded automatically **so that** nothing is lost between sessions.

| AC | Acceptance criterion | Verified by |
|---|---|---|
| 7.1 | Save writes all transactions and budgets to JSON; reload restores them exactly. | T26, transcript 2 (F) |
| 7.2 | Missing or empty file → app starts with sample data and says so. | T27, T28 |
| 7.3 | Malformed file → warning, a backup copy is kept, app still starts. | T29 |
| 7.4 | Records in the file that break a rule are skipped and reported. | T23, T30 |

### US8 — Reports (stretch)
**As a** user **I want** a text spending chart and a CSV monthly summary **so that** I can see and share my spending pattern.

| AC | Acceptance criterion | Verified by |
|---|---|---|
| 8.1 | Chart shows one bar per category with the budget limit marked and the over-budget part highlighted. | transcript 1 |
| 8.2 | CSV export contains totals and one row per category with budget status. | T31, `evidence/summary-2026-11.csv` |

## 1.3 Business rules

All rules live in `Services/TransactionValidator.cs` (BR1–BR6) and `FinanceManager.GetBudgetStatus` (BR7). Breaking a rule throws `BusinessRuleException` with the rule ID, which the UI shows as e.g. `Error: [BR1] Amount must be greater than zero.`

| ID | Rule | Boundary values tested |
|---|---|---|
| **BR1** | Transaction amount must be **> 0 and ≤ $1,000,000.00**, at most 2 decimal places. | 0 ✗, −25 ✗, 0.01 ✓, 1,000,000.00 ✓, 1,000,000.01 ✗, 10.005 ✗ (T11, T17) |
| **BR2** | Transaction ID must be a **positive integer and unique**. | existing ID 3 ✗, ID 0 ✗, duplicates in file skipped (T22, T23) |
| **BR3** | Date must be a real date between **2000-01-01 and today** (no future records). | 1999-12-31 ✗, 2000-01-01 ✓, today ✓, tomorrow ✗, 2026-02-30 ✗ (T13, T18) |
| **BR4** | Category must be supported **and allowed for the type**: Income → Salary, Other; Expense → Housing, Groceries, Transportation, Entertainment, Utilities, Healthcare, Other. | "Gambling" ✗, Salary as Expense ✗, Groceries as Income ✗ (T12, T15) |
| **BR5** | Description is required, **1–100 characters**. | blank ✗, 100 chars ✓, 101 chars ✗ (T14, T19) |
| **BR6** | Budgets only for **expense categories**, limit **> 0 and ≤ $1,000,000.00**. | Salary ✗, 0 ✗, −10 ✗ (T16) |
| **BR7** | Only **Expense** transactions **in the same calendar month** count against a budget; spending **equal** to the limit is not "over". | at limit = Near limit, +$0.01 = OVER (T20); other-month and income ignored (T21) |

## 1.4 Process diagram (as-is → to-be)

```mermaid
flowchart LR
    subgraph AS-IS["As-is: manual tracking"]
        A1[Receipts / bank app] --> A2[Copy into notebook or ad-hoc spreadsheet]
        A2 --> A3[Add up by hand at month end]
        A3 --> A4[Discover overspending too late]
    end
    subgraph TO-BE["To-be: Personal Finance Manager"]
        B1[Enter synthetic transaction] --> B2{Business rules BR1-BR5}
        B2 -- invalid --> B1
        B2 -- valid --> B3[(List of transactions)]
        B3 --> B4[LINQ: totals, groups, budget vs actual]
        B4 --> B5[Immediate over-budget alert]
        B3 --> B6[(JSON file)]
        B4 --> B7[Chart / CSV export]
    end
```

## 1.5 Use-case diagram

```mermaid
flowchart LR
    User((User))
    User --> UC1([Add transaction])
    User --> UC2([List / sort transactions])
    User --> UC3([Search / filter])
    User --> UC4([Edit transaction])
    User --> UC5([Delete + undo])
    User --> UC6([Set / remove budget])
    User --> UC7([View budget vs actual])
    User --> UC8([View financial summary])
    User --> UC9([Chart / CSV report])
    User --> UC10([Save / exit])
    UC1 -. includes .-> V([Validate business rules])
    UC4 -. includes .-> V
    UC6 -. includes .-> V
    UC1 -. extends .-> AL([Over-budget alert])
    UC4 -. extends .-> AL
    UC10 -. includes .-> P([Persist JSON])
```
