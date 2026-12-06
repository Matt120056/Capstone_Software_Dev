# Personal Finance Management System

**STY1991 Software Engineering Concepts — Capstone, Option A (Fall 2026)**
**Team:** Matt Pheaton · Priscilla Olohi Eke · Elizabeth Mueni Busy

A C# (.NET 8) console application for tracking **synthetic** income and expenses, setting monthly category budgets, and analysing spending with LINQ. Data is saved locally as JSON. No real personal or financial information is used anywhere.

## Features

- Add, list (sorted), search/filter, edit and delete transactions — with **undo** for deletes
- Validation of 7 documented business rules (amounts, unique IDs, dates, categories, descriptions, budgets)
- LINQ filtering by keyword / category / type / date range; sorting by date or amount
- Income, expenses, net balance, average and largest expense — overall or for one month
- Expenses grouped by category
- Monthly category budgets with **budget vs actual**, near-limit warning and **over-budget alert**
- JSON save/restore with safe handling of missing, empty, malformed and partly-invalid files
- Stretch goals: **text spending chart** and **monthly CSV export**
- LINQ result compared with a loop-based implementation
- 31 automated test cases with recorded expected vs actual results

## Requirements

- **Visual Studio 2022** (17.8 or later) with the *.NET desktop development* workload, **or**
- **.NET 8 SDK** for the command line (`dotnet --version` should print 8.x)

No NuGet packages are needed.

## Build and run — Visual Studio

1. Open `PersonalFinanceManager.sln`.
2. In Solution Explorer, right-click **PersonalFinanceManager** → **Set as Startup Project**.
3. **Build → Build Solution** (`Ctrl+Shift+B`).
4. **Debug → Start Without Debugging** (`Ctrl+F5`).

To run the tests: right-click **PersonalFinanceManager.Tests** → **Set as Startup Project** → `Ctrl+F5`. The window lists each test with expected and actual results and ends with `31/31 tests passed.`

## Build and run — command line

From the folder that contains `PersonalFinanceManager.sln`:

```bash
dotnet build
dotnet run --project PersonalFinanceManager                     # the app
dotnet run --project PersonalFinanceManager.Tests               # the tests (exit code 0 = all passed)
```

Optional app arguments:

```bash
dotnet run --project PersonalFinanceManager -- --reset             # start again from the sample data
dotnet run --project PersonalFinanceManager -- --data mydata.json  # use a different data file
```

## Where data is stored

- The data file is `Data/finance-data.json` **next to the executable** (e.g. `PersonalFinanceManager/bin/Debug/net8.0/Data/`). On the first build the sample file from the project is copied there; after that your saves are kept.
- CSV exports go to `exports/` next to the `Data` folder.
- If the data file is missing, empty or malformed, the app warns you and starts with the 20 sample transactions. A malformed file is backed up as `finance-data.corrupt-<timestamp>.json` first.

## Using the app

```
 1. Add transaction             6. Undo last delete
 2. List transactions (sorted)  7. Budgets (set / view vs actual)
 3. Search / filter             8. Financial summary
 4. Edit transaction            9. Reports (chart, CSV export, LINQ vs loop)
 5. Delete transaction          S. Save   0. Save and exit   X. Exit without saving
```

- Dates are entered as `yyyy-MM-dd`, months as `yyyy-MM`, amounts like `45.50`.
- Type can be `Income`/`Expense` or `I`/`E`.
- When a prompt shows a value in `[brackets]`, pressing **Enter** keeps it. On an empty prompt, Enter cancels.
- **Demo tip:** the sample data's busiest month is **2026-11** — Groceries is over budget there, Entertainment and Housing are near their limits.

## Business rules (summary)

| | Rule |
|---|---|
| BR1 | Amount > 0 and ≤ $1,000,000.00, max 2 decimals |
| BR2 | Transaction ID positive and unique |
| BR3 | Date between 2000-01-01 and today |
| BR4 | Category supported and allowed for the type (Salary = income only, etc.) |
| BR5 | Description required, 1–100 characters |
| BR6 | Budgets only for expense categories, limit > 0 and ≤ $1,000,000.00 |
| BR7 | Only expenses in the same calendar month count against a budget |

## Project structure

```
PersonalFinanceManager.sln
PersonalFinanceManager/            the application
  Models/        Transaction, TransactionType, Budget, Categories, report records
  Services/      FinanceManager (CRUD + LINQ + budgets), TransactionValidator,
                 BusinessRuleException, JsonStorage, ReportService
  UI/            ConsoleUI (menus/output), InputHelper (prompts/parsing)
  Data/          SeedData.cs, finance-data.json (sample data)
  Program.cs     start-up: load data, run UI
PersonalFinanceManager.Tests/      31-case test runner (no packages needed)
docs/
  01-Requirements.md        user stories, acceptance criteria, business rules, process & use-case diagrams
  02-Design.md              architecture, data-flow and class diagrams, collection & LINQ rationale
  03-Testing.md             test matrix (expected vs actual), transcripts, defect log
  04-Project-Management.md  backlog, sprint plans/reviews, meeting notes, contribution log
  05-Security-and-Ethics.md risk register, synthetic-data statement, AI disclosure
  evidence/                 console transcripts, test output, CSV export, git history
Progress Report 1.md
```

Diagrams are written in Mermaid and render directly on GitHub.

## Committing the final work

So the Git history shows the steps, commit in pieces rather than one upload, for example:

```bash
git checkout -b final-submission
git rm -r -q --cached --ignore-unmatch PersonalFinanceManager/bin PersonalFinanceManager/obj
git add .gitignore
git commit -m "Stop tracking build output"
git add PersonalFinanceManager/Models PersonalFinanceManager/Services
git commit -m "Add business-rule validation, budgets, safe JSON, reports"
git add PersonalFinanceManager/UI PersonalFinanceManager/Program.cs PersonalFinanceManager/Data PersonalFinanceManager/*.csproj
git commit -m "Separate console UI; edit/delete/undo; seed data"
git add PersonalFinanceManager.Tests PersonalFinanceManager.sln
git commit -m "Add 31-case test project and solution file"
git add docs README.md
git commit -m "Add requirements, design, testing, PM and security docs"
git push -u origin final-submission
```

## Data and AI notice

All transactions are fictional. AI assistance (Claude, Anthropic) was used in the final sprint; what was generated, checked and changed is described in [docs/05-Security-and-Ethics.md](docs/05-Security-and-Ethics.md#53-responsible-ai-disclosure).
