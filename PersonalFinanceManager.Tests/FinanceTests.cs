using System.Globalization;
using PersonalFinanceManager.Data;
using PersonalFinanceManager.Models;
using PersonalFinanceManager.Services;
using PersonalFinanceManager.UI;

namespace PersonalFinanceManager.Tests;

/// <summary>
/// The test matrix. Every case uses a fixed "today" of 2026-12-06 so results are repeatable.
/// Kinds: Typical, Invalid, Boundary, Empty, Duplicate, Persistence.
/// </summary>
public static class FinanceTests
{
    private static readonly DateTime Today = new(2026, 12, 6);
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static FinanceManager Seeded()
    {
        var m = new FinanceManager(new TransactionValidator(() => Today));
        m.LoadData(SeedData.GetTransactions(), SeedData.GetBudgets());
        return m;
    }

    private static FinanceManager Empty() => new(new TransactionValidator(() => Today));

    private static Transaction Tx(int id, string date, TransactionType type, string cat, decimal amt, string desc = "Test item") => new()
    {
        TransactionId = id,
        Date = DateTime.ParseExact(date, "yyyy-MM-dd", Inv),
        Type = type,
        Category = cat,
        Amount = amt,
        Description = desc
    };

    /// <summary>Runs an action and reports "Accepted" or "Rejected BRx".</summary>
    private static string Outcome(Action action)
    {
        try { action(); return "Accepted"; }
        catch (BusinessRuleException ex) { return $"Rejected {ex.RuleId}"; }
        catch (FormatException) { return "Rejected (format)"; }
    }

    private static string Money(decimal d) => d.ToString("0.00", Inv);
    private static string Ids(IEnumerable<Transaction> list) => string.Join(",", list.Select(t => t.TransactionId));

    private static string TempFile(string name) =>
        Path.Combine(Path.GetTempPath(), "pfm-tests-" + Guid.NewGuid().ToString("N")[..8], name);

    public static IEnumerable<TestCase> All()
    {
        // ------------------------------------------------------------ TYPICAL
        yield return new("T01", "Typical", "Add a valid expense",
            "ID 21, 2026-12-03, Expense, Groceries, 45.50, \"Farmers market\"",
            "Accepted; count=21; total expenses 3890.95",
            () =>
            {
                var m = Seeded();
                string r = Outcome(() => m.AddTransaction(Tx(21, "2026-12-03", TransactionType.Expense, "Groceries", 45.50m, "Farmers market")));
                return $"{r}; count={m.Transactions.Count}; total expenses {Money(m.CalculateExpenses())}";
            });

        yield return new("T02", "Typical", "Add a valid income; category case is normalised",
            "ID 21, Income, category \"salary\", 500",
            "Accepted; stored category=Salary",
            () =>
            {
                var m = Seeded();
                string r = Outcome(() => m.AddTransaction(Tx(21, "2026-12-04", TransactionType.Income, "salary", 500m, "Bonus")));
                return $"{r}; stored category={m.FindById(21)?.Category}";
            });

        yield return new("T03", "Typical", "Income, expenses and net balance for Nov 2026 (LINQ Where+Sum)",
            "Seed data, month 2026-11",
            "income=3050.00 expenses=1735.00 net=1315.00 avg=144.58 largest=#2",
            () =>
            {
                var m = Seeded();
                var s = m.GetSummary(m.GetTransactionsForMonth(2026, 11));
                return $"income={Money(s.TotalIncome)} expenses={Money(s.TotalExpenses)} net={Money(s.NetBalance)} avg={Money(s.AverageExpense)} largest=#{s.LargestExpense?.TransactionId}";
            });

        yield return new("T04", "Typical", "Group Nov expenses by category (LINQ GroupBy/Select)",
            "Seed data, month 2026-11",
            "Housing=950.00, Groceries=300.00, Utilities=170.00, Entertainment=120.00, Transportation=120.00, Other=40.00, Healthcare=35.00",
            () =>
            {
                var m = Seeded();
                return string.Join(", ", m.GetExpensesByCategory(m.GetTransactionsForMonth(2026, 11)).Select(c => $"{c.Category}={Money(c.Total)}"));
            });

        yield return new("T05", "Typical", "Combined filter: category + type + date range",
            "Category=Groceries, Type=Expense, 2026-11-01..2026-11-30",
            "IDs 3,8,12",
            () =>
            {
                var r = Seeded().Search(new TransactionFilter
                {
                    Category = "groceries", Type = TransactionType.Expense,
                    From = new DateTime(2026, 11, 1), To = new DateTime(2026, 11, 30)
                });
                return $"IDs {Ids(r)}";
            });

        yield return new("T06", "Typical", "Sort by amount descending and by date descending (LINQ OrderByDescending)",
            "Seed data",
            "amount top3=1,16,19; date top3=20,19,15",
            () =>
            {
                var m = Seeded();
                return $"amount top3={Ids(m.GetSorted(SortOption.AmountDescending).Take(3))}; date top3={Ids(m.GetSorted(SortOption.DateDescending).Take(3))}";
            });

        yield return new("T07", "Typical", "Edit an existing transaction",
            "Edit #5 amount 45 -> 60.25, description -> \"Movie + snacks\"",
            "amount=60.25 desc=Movie + snacks; Nov Entertainment=135.25",
            () =>
            {
                var m = Seeded();
                var e = m.FindById(5)!.Clone();
                e.Amount = 60.25m; e.Description = "Movie + snacks";
                m.UpdateTransaction(e);
                var t = m.FindById(5)!;
                var ent = m.GetExpensesByCategory(m.GetTransactionsForMonth(2026, 11)).First(c => c.Category == "Entertainment");
                return $"amount={Money(t.Amount)} desc={t.Description}; Nov Entertainment={Money(ent.Total)}";
            });

        yield return new("T08", "Typical", "Delete then undo (Stack, LIFO)",
            "Delete #14, delete #9, undo, undo",
            "after deletes=18; undo1=#9; undo2=#14; count=20; undo3=none",
            () =>
            {
                var m = Seeded();
                m.DeleteTransaction(14); m.DeleteTransaction(9);
                int afterDeletes = m.Transactions.Count;
                var u1 = m.UndoLastDelete(); var u2 = m.UndoLastDelete(); var u3 = m.UndoLastDelete();
                return $"after deletes={afterDeletes}; undo1=#{u1?.TransactionId}; undo2=#{u2?.TransactionId}; count={m.Transactions.Count}; undo3={(u3 == null ? "none" : "#" + u3.TransactionId)}";
            });

        yield return new("T09", "Typical", "Budget vs actual with over-budget alert (Nov 2026)",
            "Seed budgets, month 2026-11",
            "alerts=Groceries(300.00/250.00 120.0%); near=Entertainment,Housing",
            () =>
            {
                var m = Seeded();
                var status = m.GetBudgetStatus(2026, 11);
                var alerts = m.GetOverBudgetAlerts(2026, 11);
                string near = string.Join(",", status.Where(s => s.IsNearLimit).Select(s => s.Category));
                return "alerts=" + string.Join(";", alerts.Select(a => $"{a.Category}({Money(a.Spent)}/{Money(a.Limit)} {a.PercentUsed.ToString("0.0", Inv)}%)")) + $"; near={near}";
            });

        yield return new("T10", "Typical", "LINQ GroupBy result equals loop-based implementation",
            "Seed data, all months",
            "LINQ==loop: True; totals 3845.45 vs 3845.45",
            () =>
            {
                var m = Seeded();
                bool same = m.GetExpensesByCategory().SequenceEqual(ReportService.ExpensesByCategoryLoop(m.Transactions));
                return $"LINQ==loop: {same}; totals {Money(m.CalculateExpenses())} vs {Money(ReportService.TotalExpensesLoop(m.Transactions))}";
            });

        // ------------------------------------------------------------ INVALID
        yield return new("T11", "Invalid", "Reject zero and negative amounts (BR1)",
            "Amount 0, then -25.00",
            "0 -> Rejected BR1; -25 -> Rejected BR1; count=20",
            () =>
            {
                var m = Seeded();
                string a = Outcome(() => m.AddTransaction(Tx(21, "2026-12-01", TransactionType.Expense, "Other", 0m)));
                string b = Outcome(() => m.AddTransaction(Tx(22, "2026-12-01", TransactionType.Expense, "Other", -25m)));
                return $"0 -> {a}; -25 -> {b}; count={m.Transactions.Count}";
            });

        yield return new("T12", "Invalid", "Reject unsupported category and category/type mismatch (BR4)",
            "\"Gambling\" expense; \"Salary\" as Expense; \"Groceries\" as Income",
            "Gambling -> Rejected BR4; Salary/Expense -> Rejected BR4; Groceries/Income -> Rejected BR4",
            () =>
            {
                var m = Seeded();
                string a = Outcome(() => m.AddTransaction(Tx(21, "2026-12-01", TransactionType.Expense, "Gambling", 10m)));
                string b = Outcome(() => m.AddTransaction(Tx(22, "2026-12-01", TransactionType.Expense, "Salary", 10m)));
                string c = Outcome(() => m.AddTransaction(Tx(23, "2026-12-01", TransactionType.Income, "Groceries", 10m)));
                return $"Gambling -> {a}; Salary/Expense -> {b}; Groceries/Income -> {c}";
            });

        yield return new("T13", "Invalid", "Reject impossible / badly formatted / future dates (BR3)",
            "\"2026-02-30\", \"11/05/2026\", 2026-12-07 (tomorrow)",
            "2026-02-30 -> Rejected (format); 11/05/2026 -> Rejected (format); tomorrow -> Rejected BR3",
            () =>
            {
                var m = Seeded();
                string a = Outcome(() => InputHelper.ParseDate("2026-02-30"));
                string b = Outcome(() => InputHelper.ParseDate("11/05/2026"));
                string c = Outcome(() => m.AddTransaction(Tx(21, "2026-12-07", TransactionType.Expense, "Other", 10m)));
                return $"2026-02-30 -> {a}; 11/05/2026 -> {b}; tomorrow -> {c}";
            });

        yield return new("T14", "Invalid", "Reject numeric/unknown type input and blank description",
            "Type \"1\", type \"Refund\", description \"   \"",
            "\"1\" -> Rejected (format); \"Refund\" -> Rejected (format); blank desc -> Rejected BR5",
            () =>
            {
                var m = Seeded();
                string a = Outcome(() => InputHelper.ParseType("1"));
                string b = Outcome(() => InputHelper.ParseType("Refund"));
                string c = Outcome(() => m.AddTransaction(Tx(21, "2026-12-01", TransactionType.Expense, "Other", 10m, "   ")));
                return $"\"1\" -> {a}; \"Refund\" -> {b}; blank desc -> {c}";
            });

        yield return new("T15", "Invalid", "Invalid edit is rolled back (type changed to Income but category left as Groceries)",
            "Edit #3: Type -> Income, keep Groceries",
            "Rejected BR4; #3 still Expense/Groceries/125.00",
            () =>
            {
                var m = Seeded();
                var e = m.FindById(3)!.Clone();
                e.Type = TransactionType.Income;
                string r = Outcome(() => m.UpdateTransaction(e));
                var t = m.FindById(3)!;
                return $"{r}; #3 still {t.Type}/{t.Category}/{Money(t.Amount)}";
            });

        yield return new("T16", "Invalid", "Reject invalid budgets (BR6)",
            "Budget for Salary (income category); Groceries limit 0; Groceries limit -10",
            "Salary -> Rejected BR6; 0 -> Rejected BR6; -10 -> Rejected BR6; Groceries still 250.00",
            () =>
            {
                var m = Seeded();
                string a = Outcome(() => m.SetBudget("Salary", 100m));
                string b = Outcome(() => m.SetBudget("Groceries", 0m));
                string c = Outcome(() => m.SetBudget("Groceries", -10m));
                return $"Salary -> {a}; 0 -> {b}; -10 -> {c}; Groceries still {Money(m.Budgets["Groceries"].MonthlyLimit)}";
            });

        // ----------------------------------------------------------- BOUNDARY
        yield return new("T17", "Boundary", "Amount limits (BR1)",
            "0.01, 1000000.00, 1000000.01, 10.005",
            "0.01 -> Accepted; 1000000.00 -> Accepted; 1000000.01 -> Rejected BR1; 10.005 -> Rejected BR1",
            () =>
            {
                var m = Empty();
                string a = Outcome(() => m.AddTransaction(Tx(1, "2026-12-01", TransactionType.Expense, "Other", 0.01m)));
                string b = Outcome(() => m.AddTransaction(Tx(2, "2026-12-01", TransactionType.Income, "Other", 1_000_000.00m)));
                string c = Outcome(() => m.AddTransaction(Tx(3, "2026-12-01", TransactionType.Income, "Other", 1_000_000.01m)));
                string d = Outcome(() => m.AddTransaction(Tx(4, "2026-12-01", TransactionType.Expense, "Other", 10.005m)));
                return $"0.01 -> {a}; 1000000.00 -> {b}; 1000000.01 -> {c}; 10.005 -> {d}";
            });

        yield return new("T18", "Boundary", "Date limits (BR3)",
            "2000-01-01, 1999-12-31, today 2026-12-06, 2028-02-29 leap day (future)",
            "2000-01-01 -> Accepted; 1999-12-31 -> Rejected BR3; today -> Accepted; 2028-02-29 -> Rejected BR3",
            () =>
            {
                var m = Empty();
                string a = Outcome(() => m.AddTransaction(Tx(1, "2000-01-01", TransactionType.Expense, "Other", 5m)));
                string b = Outcome(() => m.AddTransaction(Tx(2, "1999-12-31", TransactionType.Expense, "Other", 5m)));
                string c = Outcome(() => m.AddTransaction(Tx(3, "2026-12-06", TransactionType.Expense, "Other", 5m)));
                string d = Outcome(() => m.AddTransaction(Tx(4, "2028-02-29", TransactionType.Expense, "Other", 5m)));
                return $"2000-01-01 -> {a}; 1999-12-31 -> {b}; today -> {c}; 2028-02-29 -> {d}";
            });

        yield return new("T19", "Boundary", "Description length 100 vs 101 characters (BR5)",
            "100 x 'a', 101 x 'a'",
            "100 chars -> Accepted; 101 chars -> Rejected BR5",
            () =>
            {
                var m = Empty();
                string a = Outcome(() => m.AddTransaction(Tx(1, "2026-12-01", TransactionType.Expense, "Other", 5m, new string('a', 100))));
                string b = Outcome(() => m.AddTransaction(Tx(2, "2026-12-01", TransactionType.Expense, "Other", 5m, new string('a', 101))));
                return $"100 chars -> {a}; 101 chars -> {b}";
            });

        yield return new("T20", "Boundary", "Spending exactly at the budget limit is not an alert; one cent over is (BR7)",
            "Budget Healthcare 35.00 vs Nov spend 35.00; then add 0.01",
            "at limit: Near limit, over=False; +0.01: OVER BUDGET, over=True",
            () =>
            {
                var m = Seeded();
                m.SetBudget("Healthcare", 35m);
                var s1 = m.GetBudgetStatus(2026, 11).First(s => s.Category == "Healthcare");
                m.AddTransaction(Tx(21, "2026-11-20", TransactionType.Expense, "Healthcare", 0.01m, "Bandages"));
                var s2 = m.GetBudgetStatus(2026, 11).First(s => s.Category == "Healthcare");
                return $"at limit: {s1.StatusLabel}, over={s1.IsOverBudget}; +0.01: {s2.StatusLabel}, over={s2.IsOverBudget}";
            });

        yield return new("T21", "Boundary", "Only same-month expenses count toward a budget (BR7)",
            "Add Groceries 500 in Oct and Income/Other 999 in Nov; check Nov Groceries",
            "Nov Groceries spent=300.00 (unchanged); Oct Groceries spent=710.45",
            () =>
            {
                var m = Seeded();
                m.AddTransaction(Tx(21, "2026-10-20", TransactionType.Expense, "Groceries", 500m, "Party food"));
                m.AddTransaction(Tx(22, "2026-11-20", TransactionType.Income, "Other", 999m, "Sold bike"));
                var nov = m.GetBudgetStatus(2026, 11).First(s => s.Category == "Groceries");
                var oct = m.GetBudgetStatus(2026, 10).First(s => s.Category == "Groceries");
                return $"Nov Groceries spent={Money(nov.Spent)} (unchanged); Oct Groceries spent={Money(oct.Spent)}";
            });

        // ---------------------------------------------------------- DUPLICATE
        yield return new("T22", "Duplicate", "Reject duplicate transaction ID on add (BR2)",
            "Add new transaction with existing ID 3",
            "Rejected BR2; count=20; #3 description=Weekly groceries",
            () =>
            {
                var m = Seeded();
                string r = Outcome(() => m.AddTransaction(Tx(3, "2026-12-01", TransactionType.Expense, "Other", 10m, "Imposter")));
                return $"{r}; count={m.Transactions.Count}; #3 description={m.FindById(3)!.Description}";
            });

        yield return new("T23", "Duplicate", "Duplicate IDs inside a loaded file are skipped, not merged",
            "Load list containing ID 1 twice and ID 0",
            "loaded=1; skipped=2",
            () =>
            {
                var m = Empty();
                int skipped = m.LoadData(new[]
                {
                    Tx(1, "2026-11-01", TransactionType.Income, "Salary", 100m),
                    Tx(1, "2026-11-02", TransactionType.Expense, "Other", 5m),
                    Tx(0, "2026-11-03", TransactionType.Expense, "Other", 5m)
                }, null);
                return $"loaded={m.Transactions.Count}; skipped={skipped}";
            });

        // -------------------------------------------------------------- EMPTY
        yield return new("T24", "Empty", "All queries behave on an empty dataset",
            "No transactions, one budget (Groceries 100)",
            "income=0.00 expenses=0.00 net=0.00 avg=0.00 largest=none; groups=0; search=0; months=0; nextId=1; Groceries spent=0.00; delete=False; undo=none",
            () =>
            {
                var m = Empty();
                m.SetBudget("Groceries", 100m);
                var s = m.GetSummary();
                return $"income={Money(s.TotalIncome)} expenses={Money(s.TotalExpenses)} net={Money(s.NetBalance)} avg={Money(s.AverageExpense)} largest={(s.LargestExpense == null ? "none" : "?")}; " +
                       $"groups={m.GetExpensesByCategory().Count}; search={m.Search(new TransactionFilter { Keyword = "rent" }).Count}; months={m.GetAvailableMonths().Count}; nextId={m.NextId()}; " +
                       $"Groceries spent={Money(m.GetBudgetStatus(2026, 12)[0].Spent)}; delete={m.DeleteTransaction(1)}; undo={(m.UndoLastDelete() == null ? "none" : "?")}";
            });

        yield return new("T25", "Empty", "Search with no matches returns an empty list",
            "Keyword \"yacht\"",
            "matches=0",
            () => $"matches={Seeded().Search(new TransactionFilter { Keyword = "yacht" }).Count}");

        // -------------------------------------------------------- PERSISTENCE
        yield return new("T26", "Persistence", "Save / reload round trip keeps every field",
            "Seed + edited #18 (cents) + extra budget; save; load into new manager",
            "status=Loaded; transactions=20; budgets=6; identical=True",
            () =>
            {
                var m = Seeded();
                m.SetBudget("Healthcare", 80.5m);
                string path = TempFile("data.json");
                var storage = new JsonStorage(path);
                storage.Save(m.Transactions, m.Budgets.Values, out _);

                var result = storage.Load();
                var m2 = Empty();
                m2.LoadData(result.Transactions, result.Budgets);

                bool same = m.Transactions.Zip(m2.Transactions).All(p =>
                    p.First.TransactionId == p.Second.TransactionId && p.First.Date == p.Second.Date &&
                    p.First.Type == p.Second.Type && p.First.Category == p.Second.Category &&
                    p.First.Amount == p.Second.Amount && p.First.Description == p.Second.Description)
                    && m.Budgets.All(b => m2.Budgets.TryGetValue(b.Key, out var b2) && b2.MonthlyLimit == b.Value.MonthlyLimit);
                return $"status={result.Status}; transactions={m2.Transactions.Count}; budgets={m2.Budgets.Count}; identical={same}";
            });

        yield return new("T27", "Persistence", "Missing file is handled without an exception",
            "Load from a path that does not exist",
            "status=Missing; transactions=0",
            () =>
            {
                var r = new JsonStorage(TempFile("nope.json")).Load();
                return $"status={r.Status}; transactions={r.Transactions.Count}";
            });

        yield return new("T28", "Persistence", "Empty / whitespace file is handled",
            "File containing \"   \\n\"",
            "status=Empty; transactions=0",
            () =>
            {
                string path = TempFile("empty.json");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, "   \n");
                var r = new JsonStorage(path).Load();
                return $"status={r.Status}; transactions={r.Transactions.Count}";
            });

        yield return new("T29", "Persistence", "Malformed JSON is reported and backed up, original left intact",
            "File containing '{ \"Transactions\": [ {\"TransactionId\": 1, '",
            "status=Corrupt; backup exists=True; original unchanged=True",
            () =>
            {
                string path = TempFile("bad.json");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                const string bad = "{ \"Transactions\": [ {\"TransactionId\": 1, ";
                File.WriteAllText(path, bad);
                var r = new JsonStorage(path).Load();
                return $"status={r.Status}; backup exists={r.BackupPath != null && File.Exists(r.BackupPath)}; original unchanged={File.ReadAllText(path) == bad}";
            });

        yield return new("T30", "Persistence", "Valid JSON with a rule-breaking record: good records load, bad one skipped",
            "File with 2 transactions, one has Amount -50 and wrong-type enum value",
            "status=Loaded; loaded=1; skipped=1",
            () =>
            {
                string path = TempFile("partial.json");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, """
                {
                  "Transactions": [
                    { "TransactionId": 1, "Date": "2026-11-01", "Type": "Income", "Category": "Salary", "Amount": 100, "Description": "Pay" },
                    { "TransactionId": 2, "Date": "2026-11-02", "Type": "Expense", "Category": "Other", "Amount": -50, "Description": "Bad" }
                  ],
                  "Budgets": []
                }
                """);
                var r = new JsonStorage(path).Load();
                var m = Empty();
                int skipped = m.LoadData(r.Transactions, r.Budgets);
                return $"status={r.Status}; loaded={m.Transactions.Count}; skipped={skipped}";
            });

        yield return new("T31", "Typical", "Monthly CSV export (stretch goal) with formula-injection guard",
            "Export 2026-11; CSV field \"=SUM(A1)\"",
            "header ok=True; Groceries row=Groceries,3,300.00,250.00,-50.00,OVER BUDGET; guarded='=SUM(A1)",
            () =>
            {
                var csv = ReportService.BuildMonthlyCsv(Seeded(), 2026, 11);
                var lines = csv.Split('\n').Select(l => l.TrimEnd('\r')).ToList();
                return $"header ok={lines[0] == "Monthly Summary,2026-11" && lines[1] == "Total Income,3050.00"}; " +
                       $"Groceries row={lines.First(l => l.StartsWith("Groceries"))}; guarded={ReportService.Csv("=SUM(A1)")}";
            });
    }
}
