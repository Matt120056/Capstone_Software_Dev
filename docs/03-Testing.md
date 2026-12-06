# 3. Verification — Test Matrix, Evidence and Defect Log

## 3.1 How the tests are run

The test project `PersonalFinanceManager.Tests` is a small, self-contained test runner (no NuGet packages needed, so it builds offline and in any lab). Every test case records an **expected** result and the **actual** result produced by the code; a case passes only if they match exactly. All tests use a fixed "today" of **2026-12-06** so date rules give the same answer whenever they're run.

```bash
dotnet run --project PersonalFinanceManager.Tests            # print results (exit code 0 = all pass)
dotnet run --project PersonalFinanceManager.Tests -- --md results.md   # also write this table
```

In Visual Studio: right-click **PersonalFinanceManager.Tests → Set as Startup Project → Ctrl+F5**.

Coverage of the required categories:

| Required category | Test cases |
|---|---|
| Typical | T01–T10, T31 |
| Invalid input | T11–T16 |
| Boundary | T17–T21 |
| Empty dataset | T24, T25 |
| Duplicate | T22, T23 |
| Save / reload round trip | T26 (plus T27–T30 for missing, empty, malformed and partly-invalid files) |

## 3.2 Test matrix (expected vs actual)

| ID | Type | Test case | Input / steps | Expected result | Actual result | Status |
|---|---|---|---|---|---|---|
| T01 | Typical | Add a valid expense | ID 21, 2026-12-03, Expense, Groceries, 45.50, "Farmers market" | Accepted; count=21; total expenses 3890.95 | Accepted; count=21; total expenses 3890.95 | PASS |
| T02 | Typical | Add a valid income; category case is normalised | ID 21, Income, category "salary", 500 | Accepted; stored category=Salary | Accepted; stored category=Salary | PASS |
| T03 | Typical | Income, expenses and net balance for Nov 2026 (LINQ Where+Sum) | Seed data, month 2026-11 | income=3050.00 expenses=1735.00 net=1315.00 avg=144.58 largest=#2 | income=3050.00 expenses=1735.00 net=1315.00 avg=144.58 largest=#2 | PASS |
| T04 | Typical | Group Nov expenses by category (LINQ GroupBy/Select) | Seed data, month 2026-11 | Housing=950.00, Groceries=300.00, Utilities=170.00, Entertainment=120.00, Transportation=120.00, Other=40.00, Healthcare=35.00 | Housing=950.00, Groceries=300.00, Utilities=170.00, Entertainment=120.00, Transportation=120.00, Other=40.00, Healthcare=35.00 | PASS |
| T05 | Typical | Combined filter: category + type + date range | Category=Groceries, Type=Expense, 2026-11-01..2026-11-30 | IDs 3,8,12 | IDs 3,8,12 | PASS |
| T06 | Typical | Sort by amount descending and by date descending (LINQ OrderByDescending) | Seed data | amount top3=1,16,19; date top3=20,19,15 | amount top3=1,16,19; date top3=20,19,15 | PASS |
| T07 | Typical | Edit an existing transaction | Edit #5 amount 45 -> 60.25, description -> "Movie + snacks" | amount=60.25 desc=Movie + snacks; Nov Entertainment=135.25 | amount=60.25 desc=Movie + snacks; Nov Entertainment=135.25 | PASS |
| T08 | Typical | Delete then undo (Stack, LIFO) | Delete #14, delete #9, undo, undo | after deletes=18; undo1=#9; undo2=#14; count=20; undo3=none | after deletes=18; undo1=#9; undo2=#14; count=20; undo3=none | PASS |
| T09 | Typical | Budget vs actual with over-budget alert (Nov 2026) | Seed budgets, month 2026-11 | alerts=Groceries(300.00/250.00 120.0%); near=Entertainment,Housing | alerts=Groceries(300.00/250.00 120.0%); near=Entertainment,Housing | PASS |
| T10 | Typical | LINQ GroupBy result equals loop-based implementation | Seed data, all months | LINQ==loop: True; totals 3845.45 vs 3845.45 | LINQ==loop: True; totals 3845.45 vs 3845.45 | PASS |
| T11 | Invalid | Reject zero and negative amounts (BR1) | Amount 0, then -25.00 | 0 -> Rejected BR1; -25 -> Rejected BR1; count=20 | 0 -> Rejected BR1; -25 -> Rejected BR1; count=20 | PASS |
| T12 | Invalid | Reject unsupported category and category/type mismatch (BR4) | "Gambling" expense; "Salary" as Expense; "Groceries" as Income | Gambling -> Rejected BR4; Salary/Expense -> Rejected BR4; Groceries/Income -> Rejected BR4 | Gambling -> Rejected BR4; Salary/Expense -> Rejected BR4; Groceries/Income -> Rejected BR4 | PASS |
| T13 | Invalid | Reject impossible / badly formatted / future dates (BR3) | "2026-02-30", "11/05/2026", 2026-12-07 (tomorrow) | 2026-02-30 -> Rejected (format); 11/05/2026 -> Rejected (format); tomorrow -> Rejected BR3 | 2026-02-30 -> Rejected (format); 11/05/2026 -> Rejected (format); tomorrow -> Rejected BR3 | PASS |
| T14 | Invalid | Reject numeric/unknown type input and blank description | Type "1", type "Refund", description "   " | "1" -> Rejected (format); "Refund" -> Rejected (format); blank desc -> Rejected BR5 | "1" -> Rejected (format); "Refund" -> Rejected (format); blank desc -> Rejected BR5 | PASS |
| T15 | Invalid | Invalid edit is rolled back (type changed to Income but category left as Groceries) | Edit #3: Type -> Income, keep Groceries | Rejected BR4; #3 still Expense/Groceries/125.00 | Rejected BR4; #3 still Expense/Groceries/125.00 | PASS |
| T16 | Invalid | Reject invalid budgets (BR6) | Budget for Salary (income category); Groceries limit 0; Groceries limit -10 | Salary -> Rejected BR6; 0 -> Rejected BR6; -10 -> Rejected BR6; Groceries still 250.00 | Salary -> Rejected BR6; 0 -> Rejected BR6; -10 -> Rejected BR6; Groceries still 250.00 | PASS |
| T17 | Boundary | Amount limits (BR1) | 0.01, 1000000.00, 1000000.01, 10.005 | 0.01 -> Accepted; 1000000.00 -> Accepted; 1000000.01 -> Rejected BR1; 10.005 -> Rejected BR1 | 0.01 -> Accepted; 1000000.00 -> Accepted; 1000000.01 -> Rejected BR1; 10.005 -> Rejected BR1 | PASS |
| T18 | Boundary | Date limits (BR3) | 2000-01-01, 1999-12-31, today 2026-12-06, 2028-02-29 leap day (future) | 2000-01-01 -> Accepted; 1999-12-31 -> Rejected BR3; today -> Accepted; 2028-02-29 -> Rejected BR3 | 2000-01-01 -> Accepted; 1999-12-31 -> Rejected BR3; today -> Accepted; 2028-02-29 -> Rejected BR3 | PASS |
| T19 | Boundary | Description length 100 vs 101 characters (BR5) | 100 x 'a', 101 x 'a' | 100 chars -> Accepted; 101 chars -> Rejected BR5 | 100 chars -> Accepted; 101 chars -> Rejected BR5 | PASS |
| T20 | Boundary | Spending exactly at the budget limit is not an alert; one cent over is (BR7) | Budget Healthcare 35.00 vs Nov spend 35.00; then add 0.01 | at limit: Near limit, over=False; +0.01: OVER BUDGET, over=True | at limit: Near limit, over=False; +0.01: OVER BUDGET, over=True | PASS |
| T21 | Boundary | Only same-month expenses count toward a budget (BR7) | Add Groceries 500 in Oct and Income/Other 999 in Nov; check Nov Groceries | Nov Groceries spent=300.00 (unchanged); Oct Groceries spent=710.45 | Nov Groceries spent=300.00 (unchanged); Oct Groceries spent=710.45 | PASS |
| T22 | Duplicate | Reject duplicate transaction ID on add (BR2) | Add new transaction with existing ID 3 | Rejected BR2; count=20; #3 description=Weekly groceries | Rejected BR2; count=20; #3 description=Weekly groceries | PASS |
| T23 | Duplicate | Duplicate IDs inside a loaded file are skipped, not merged | Load list containing ID 1 twice and ID 0 | loaded=1; skipped=2 | loaded=1; skipped=2 | PASS |
| T24 | Empty | All queries behave on an empty dataset | No transactions, one budget (Groceries 100) | income=0.00 expenses=0.00 net=0.00 avg=0.00 largest=none; groups=0; search=0; months=0; nextId=1; Groceries spent=0.00; delete=False; undo=none | income=0.00 expenses=0.00 net=0.00 avg=0.00 largest=none; groups=0; search=0; months=0; nextId=1; Groceries spent=0.00; delete=False; undo=none | PASS |
| T25 | Empty | Search with no matches returns an empty list | Keyword "yacht" | matches=0 | matches=0 | PASS |
| T26 | Persistence | Save / reload round trip keeps every field | Seed + edited #18 (cents) + extra budget; save; load into new manager | status=Loaded; transactions=20; budgets=6; identical=True | status=Loaded; transactions=20; budgets=6; identical=True | PASS |
| T27 | Persistence | Missing file is handled without an exception | Load from a path that does not exist | status=Missing; transactions=0 | status=Missing; transactions=0 | PASS |
| T28 | Persistence | Empty / whitespace file is handled | File containing "   \n" | status=Empty; transactions=0 | status=Empty; transactions=0 | PASS |
| T29 | Persistence | Malformed JSON is reported and backed up, original left intact | File containing '{ "Transactions": [ {"TransactionId": 1, ' | status=Corrupt; backup exists=True; original unchanged=True | status=Corrupt; backup exists=True; original unchanged=True | PASS |
| T30 | Persistence | Valid JSON with a rule-breaking record: good records load, bad one skipped | File with 2 transactions, one has Amount -50 and wrong-type enum value | status=Loaded; loaded=1; skipped=1 | status=Loaded; loaded=1; skipped=1 | PASS |
| T31 | Typical | Monthly CSV export (stretch goal) with formula-injection guard | Export 2026-11; CSV field "=SUM(A1)" | header ok=True; Groceries row=Groceries,3,300.00,250.00,-50.00,OVER BUDGET; guarded='=SUM(A1) | header ok=True; Groceries row=Groceries,3,300.00,250.00,-50.00,OVER BUDGET; guarded='=SUM(A1) | PASS |

**31/31 passed** — generated by `dotnet run --project PersonalFinanceManager.Tests` on 2026-12-06 (exit code 0).

Full console output: [`evidence/test-run-output.txt`](evidence/test-run-output.txt)

> **Note on the first test run:** the first run reported 28/31 — three failures in T01, T09 and T10. On investigation the *code* was right and the *expected values* were wrong (we mis-added the October/December totals and listed two near-limit categories in the wrong order). The expected values were corrected and the rerun passed 31/31. This is logged as D-09 below so the history is honest.

## 3.3 Console transcripts (representative results)

Transcripts were captured by piping a scripted input file into the real program; user input is echoed after each prompt.

| File | What it demonstrates |
|---|---|
| [`evidence/transcript-1-core-features.txt`](evidence/transcript-1-core-features.txt) | Sorted list; combined search; add with rejected inputs (type "1", "Pizza", −5, 0, "abc") and immediate over-budget alert; duplicate ID / impossible date / future date rejected; edit; edit with type change (D-08 fix); delete + undo; budget vs actual with **OVER BUDGET**; invalid budget rejected; monthly and all-time summary with GroupBy; text chart; CSV export; monthly totals; LINQ vs loop; save and exit |
| [`evidence/transcript-2-persistence-and-empty-data.txt`](evidence/transcript-2-persistence-and-empty-data.txt) | Missing file, empty file, malformed file (backup kept), file with invalid/duplicate records (skipped and reported), empty dataset across all menus, save → restart → data restored |
| [`evidence/summary-2026-11.csv`](evidence/summary-2026-11.csv) | CSV produced by the export in transcript 1 |
| [`evidence/defects-original-code-transcript.txt`](evidence/defects-original-code-transcript.txt) | Reproduction of defects D-01–D-06 on the Check-in 1 code |

Excerpt — over-budget alert and budget table (transcript 1):

```
Amount: -5
Error: [BR1] Amount must be greater than zero.
Amount: 62.40
Description: Holiday baking supplies
Transaction added:
  21 | 2026-11-25 | Expense | Groceries      |       $62.40 | Holiday baking supplies
ALERT: Groceries is over budget for 2026-11: $362.40 of $250.00 (145.0%).

Budget vs actual for 2026-11
Category             Budget        Spent    Remaining    Used  Status
Groceries           $250.00      $362.40     -$112.40  145.0%  OVER BUDGET
```

Excerpt — malformed JSON (transcript 2):

```
Warning: Data file is malformed (Expected depth to be zero at the end of the JSON payload). A copy was kept at /tmp/pers/corrupt.corrupt-20261206-161727.json.
Starting with 20 synthetic sample transactions and 5 budgets.
```

> Screenshots: for the presentation, run the app in Visual Studio and screenshot menu 7 → 1 (budget table, red/yellow alerts) and menu 9 → 1 (chart). The colours only show in a real console, not in the text transcripts.

## 3.4 Defect log

| ID | Found | How found | Description | Severity | Root cause | Fix | Retest |
|---|---|---|---|---|---|---|---|
| D-01 | Dec 6 | Manual test of Check-in 1 code | App started with **0 transactions**; the 15 sample records were never loaded. | High | `SeedData.GetTransactions()` was never called, and `finance-data.json` was empty. | `Program` loads seed data whenever the file is missing, empty or corrupt; sample JSON with 20 records added. | Transcript 2 cases A–C; T27, T28 ✅ |
| D-02 | Dec 6 | Manual test (see evidence file) | **Negative amount, zero amount, duplicate ID and category "Pizza" were accepted and saved.** | Critical | `AddTransaction` contained only `TODO` comments; no validation. | New `TransactionValidator` enforcing BR1–BR5, used by UI, `FinanceManager` and `LoadData`. | T11, T12, T17, T22 ✅ |
| D-03 | Dec 6 | Manual test | Type **"1"** accepted as Expense (and "0" as Income). | Medium | `Enum.TryParse` accepts numeric strings, and `Enum.IsDefined(1)` is true. | `InputHelper.ParseType` only accepts Income/Expense/I/E. JSON now stores enums as text. | T14 ✅ |
| D-04 | Dec 6 | Manual test | Date **"03/04/2026"** accepted — stored as March 4 here, would be April 3 on a UK-format PC. No future-date check. | Medium | `DateTime.TryParse` uses the PC's regional settings. | Strict `yyyy-MM-dd` with `TryParseExact` + BR3 range check. | T13, T18 ✅ |
| D-05 | Dec 6 | Manual test | Budgets **"groceries" and "Groceries" stored as two budgets**; budgets could be set for any text or negative limits. | Medium | Default (case-sensitive) dictionary key; no validation. | Case-insensitive comparer, category normalisation, BR6. | T16 ✅ |
| D-06 | Dec 6 | Manual test (Linux / no regional culture) | Money printed as **"¤5.00"** instead of "$5.00". | Low | `:C` format depends on the machine's culture. | Culture fixed to en-CA for display, invariant for input parsing. | Transcripts show `$` ✅ |
| D-07 | Dec 6 | Code review | Data file path `Data/finance-data.json` is **relative to the working directory**, so Visual Studio (runs from `bin\Debug\net8.0`) and `dotnet run` (runs from project folder) read different files. | Medium | Relative path. | Path built from `AppContext.BaseDirectory`; sample file copied to output on build; `--data` override. | Transcripts 1–2 ✅ |
| D-08 | Dec 6 | Running transcript 1 on the **new** code | Editing #3 and changing type to Income kept "Groceries" as the default category; the edit failed only at the end with BR4 and **all typed changes were lost**. | Medium | Edit flow offered the old category as default even when no longer valid. | If the old category isn't allowed for the new type, a warning is shown and a new category must be chosen. | Transcript 1 (edit #3) ✅; T15 still confirms rollback ✅ |
| D-09 | Dec 6 | First test run (28/31) | T01, T09, T10 failed. | Low (test defect) | Wrong expected values in the tests (arithmetic + ordering), not a code fault. | Expected values recalculated by hand and corrected. | 31/31 ✅ |
