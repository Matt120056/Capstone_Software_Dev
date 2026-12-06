# 2. Design — Personal Finance Management System

## 2.1 Architecture (layers)

The code is split into four layers, each in its own folder/namespace. Only the UI layer touches `Console`; only the persistence layer touches the file system (apart from CSV export). This made the business logic testable without a console.

| Layer | Folder | Classes | Responsibility |
|---|---|---|---|
| Data models | `Models/` | `Transaction`, `TransactionType`, `Budget`, `Categories`, `CategoryTotal`, `BudgetStatus`, `FinancialSummary` | Plain data + the fixed category lists |
| Business operations | `Services/` | `FinanceManager`, `TransactionValidator`, `BusinessRuleException`, `ReportService` | CRUD, business rules, LINQ queries, budgets, reports |
| Persistence | `Services/` | `JsonStorage`, `LoadResult`, `LoadStatus` | JSON save/load with System.Text.Json, safe failure handling |
| Presentation | `UI/`, `Program.cs` | `ConsoleUI`, `InputHelper`, `Program` | Menus, prompts, formatting, start-up wiring |
| Sample data | `Data/` | `SeedData`, `finance-data.json` | 20 synthetic transactions + 5 budgets |
| Tests | `PersonalFinanceManager.Tests/` | `FinanceTests`, `TestRunner` | 31-case test matrix with expected vs actual |

## 2.2 Architecture / data-flow diagram

```mermaid
flowchart TB
    U((User)) -- keyboard --> UI[ConsoleUI + InputHelper<br/>presentation]
    UI -- formatted text --> U
    UI -- commands / Transaction objects --> FM[FinanceManager<br/>business operations]
    FM -- validate --> V[TransactionValidator<br/>BR1-BR6]
    V -- BusinessRuleException --> UI
    FM -- results: lists, summaries, BudgetStatus --> UI
    FM <-- List / Dictionary / Stack --> MEM[(In-memory collections)]
    UI -- report requests --> RS[ReportService<br/>chart, CSV, loop comparison]
    RS -- reads --> FM
    RS -- writes --> CSV[(exports/summary-yyyy-MM.csv)]
    P[Program.cs] -- Load at start --> JS[JsonStorage]
    UI -- Save --> JS
    JS <-- System.Text.Json --> FILE[(Data/finance-data.json)]
    JS -- LoadResult: Loaded / Missing / Empty / Corrupt --> P
    P -- LoadData: invalid records skipped --> FM
    SEED[SeedData] -- if file missing/empty/corrupt --> P
```

## 2.3 Class diagram

```mermaid
classDiagram
    direction LR
    class Transaction {
        +int TransactionId
        +DateTime Date
        +TransactionType Type
        +string Category
        +decimal Amount
        +string Description
        +Clone() Transaction
        +ToString() string
    }
    class TransactionType {
        <<enumeration>>
        Income
        Expense
    }
    class Budget {
        +string Category
        +decimal MonthlyLimit
    }
    class Categories {
        <<static>>
        +string[] Expense
        +string[] Income
        +string[] All
        +ForType(type) string[]
        +Normalize(category) string?
    }
    class BudgetStatus {
        <<record>>
        +string Category
        +decimal Limit
        +decimal Spent
        +decimal Remaining
        +decimal PercentUsed
        +bool IsOverBudget
        +bool IsNearLimit
    }
    class CategoryTotal {
        <<record>>
        +string Category
        +int Count
        +decimal Total
    }
    class FinancialSummary {
        <<record>>
        +decimal TotalIncome
        +decimal TotalExpenses
        +decimal NetBalance
        +int TransactionCount
        +decimal AverageExpense
        +Transaction? LargestExpense
    }
    class FinanceManager {
        -List~Transaction~ _transactions
        -Dictionary~string,Budget~ _budgets
        -Stack~Transaction~ _deleted
        +AddTransaction(t)
        +UpdateTransaction(t)
        +DeleteTransaction(id) bool
        +UndoLastDelete() Transaction?
        +Search(filter) List~Transaction~
        +Sort(source, option) List~Transaction~
        +GetSummary(subset) FinancialSummary
        +GetExpensesByCategory(subset) List~CategoryTotal~
        +SetBudget(category, limit)
        +GetBudgetStatus(year, month) List~BudgetStatus~
        +LoadData(transactions, budgets) int
    }
    class TransactionValidator {
        +Validate(t, existing, ignoreId)
        +ValidateAmount(amount)
        +ValidateDate(date)
        +ValidateCategory(cat, type) string
        +ValidateBudget(cat, limit) string
    }
    class BusinessRuleException {
        +string RuleId
    }
    class TransactionFilter {
        +string? Keyword
        +string? Category
        +TransactionType? Type
        +DateTime? From
        +DateTime? To
    }
    class JsonStorage {
        +string FilePath
        +Save(transactions, budgets, out message) bool
        +Load() LoadResult
    }
    class LoadResult {
        +LoadStatus Status
        +List~Transaction~ Transactions
        +List~Budget~ Budgets
        +string Message
    }
    class ReportService {
        <<static>>
        +ExpensesByCategoryLoop(list) List~CategoryTotal~
        +BuildSpendingChart(totals, budgets) string
        +BuildMonthlyCsv(manager, year, month) string
    }
    class ConsoleUI {
        +Run()
        +Save() bool
    }
    class InputHelper {
        <<static>>
        +Prompt~T~(label, parse, default) T
        +ParseDate(s) DateTime
        +ParseType(s) TransactionType
    }

    Transaction --> TransactionType
    FinanceManager "1" o-- "*" Transaction
    FinanceManager "1" o-- "*" Budget
    FinanceManager --> TransactionValidator
    FinanceManager ..> TransactionFilter
    FinanceManager ..> BudgetStatus
    FinanceManager ..> CategoryTotal
    FinanceManager ..> FinancialSummary
    TransactionValidator ..> Categories
    TransactionValidator ..> BusinessRuleException
    JsonStorage ..> LoadResult
    ReportService ..> FinanceManager
    ConsoleUI --> FinanceManager
    ConsoleUI --> JsonStorage
    ConsoleUI ..> ReportService
    ConsoleUI ..> InputHelper
```

## 2.4 Collection choices (and why)

| Structure | Where | Real use case / justification |
|---|---|---|
| `List<Transaction>` | `FinanceManager._transactions` | The core collection. Transactions are added, edited in place (by index) and removed; order is kept; it is the source for every LINQ query. A list grows as needed, unlike an array. |
| `Dictionary<string, Budget>` | `FinanceManager._budgets` | Exactly **one budget per category**. Lookup by category is O(1) when calculating budget status, and setting a budget for an existing category simply replaces it. The key comparer is **case-insensitive** so "groceries" and "Groceries" can't become two budgets (fixed defect D-05). |
| `Stack<Transaction>` | `FinanceManager._deleted` | **Undo delete.** The user expects the *most recent* deletion to come back first — last-in, first-out is exactly a stack. Capped at 10 items. This is the mitigation for risk R4 (accidental deletion). |
| `string[]` | `Categories.Expense / Income / All` | The category list is fixed at compile time and only read, never resized, so an array is the simplest fit. |
| `Dictionary<string, decimal>` | `ReportService.ExpensesByCategoryLoop` | The manual (non-LINQ) way of grouping: category → running total. Used to compare against LINQ `GroupBy`. |

A `Queue` was considered for "recent activity" but there was no requirement that needed first-in-first-out processing, so it was left out rather than added for decoration.

## 2.5 LINQ queries

| # | Method | LINQ operators | Purpose |
|---|---|---|---|
| Q1 | `FinanceManager.Search` | `Where` (chained, up to 5), `OrderBy`, `ThenBy` | Filter by keyword, category, type, date range |
| Q2 | `FinanceManager.Sort` | `OrderBy`, `OrderByDescending`, `ThenBy` | Sort by date or amount, stable tie-break on ID |
| Q3 | `FinanceManager.GetSummary` | `Where`, `Sum`, `Average`, `Count`, `OrderByDescending`, `FirstOrDefault` | Income, expenses, net, average and largest expense |
| Q4 | `FinanceManager.GetExpensesByCategory` | `Where`, `GroupBy`, `Select`, `Count`, `Sum`, `OrderByDescending` | Spending per category |
| Q5 | `FinanceManager.GetAvailableMonths` | `Select`, `Distinct`, `OrderByDescending` | Months that contain data |
| Q6 | `FinanceManager.GetBudgetStatus` | Q4 + `ToDictionary`, `Select`, `OrderByDescending` | Budget vs actual for a month |
| Q7 | `TransactionValidator.ValidateId` | `Any` | Duplicate-ID check |
| Q8 | `FinanceManager.NextId` | `Max` | Suggest the next free ID |

### LINQ vs loop comparison

`GetExpensesByCategory` (LINQ) is compared with `ReportService.ExpensesByCategoryLoop` (foreach + Dictionary + manual sort):

```csharp
// LINQ (5 lines)
return transactions
    .Where(t => t.Type == TransactionType.Expense)
    .GroupBy(t => t.Category)
    .Select(g => new CategoryTotal(g.Key, g.Count(), g.Sum(t => t.Amount)))
    .OrderByDescending(c => c.Total).ThenBy(c => c.Category)
    .ToList();
```

```csharp
// Loop (about 25 lines) – abbreviated
foreach (var t in transactions)
{
    if (t.Type != TransactionType.Expense) continue;
    if (!totals.ContainsKey(t.Category)) { totals[t.Category] = 0m; counts[t.Category] = 0; }
    totals[t.Category] += t.Amount;
    counts[t.Category]++;
}
// ...then build a List<CategoryTotal> and sort it with a custom comparison
```

**Result:** identical categories, counts, totals and order (test T10; menu 9 → 4 shows it live: $3,907.85 both ways in transcript 1).
**Why we prefer LINQ here:** it states *what* we want rather than *how*, the ordering rule is visible in one place, and there is no manual dictionary bookkeeping where a bug could hide. The loop is useful for understanding what `GroupBy` does internally and is marginally faster on huge lists, but at the size of personal-finance data (hundreds of records) the difference is irrelevant.

## 2.6 Key design decisions

- **Validation in one class.** The UI validates each field as it's typed (so only that field is re-asked), and `FinanceManager` validates the whole object again before storing it. Both call the same `TransactionValidator`, so the rules can't drift apart.
- **Injectable clock.** The "no future dates" rule uses `Func<DateTime>` so tests use a fixed "today" (2026-12-06) and stay repeatable.
- **Copies, not references.** `FinanceManager` stores clones, so a caller can't change a stored transaction without going through validation.
- **Safe JSON.** `Load()` returns a status instead of throwing. Saves go to a `.tmp` file first and are then moved over the real file, so a crash mid-save can't corrupt the data. A malformed file is backed up before anything can overwrite it.
- **Data path next to the executable** (`AppContext.BaseDirectory/Data`) so Visual Studio and `dotnet run` use the same file (fixed defect D-07). `--data <path>` overrides it.
- **Culture.** The app formats money as en-CA (`$1,234.56`) and parses input with the invariant culture so `.` is always the decimal point, whatever the PC's regional settings (fixed defect D-06).
