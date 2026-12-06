using PersonalFinanceManager.Models;
using PersonalFinanceManager.Services;

namespace PersonalFinanceManager.UI;

/// <summary>
/// Presentation layer: menus, prompts and formatted output only.
/// All rules and calculations are delegated to FinanceManager / ReportService.
/// </summary>
public class ConsoleUI
{
    private readonly FinanceManager _manager;
    private readonly JsonStorage _storage;
    private readonly string _exportFolder;
    private bool _unsavedChanges;

    public ConsoleUI(FinanceManager manager, JsonStorage storage, string exportFolder)
    {
        _manager = manager;
        _storage = storage;
        _exportFolder = exportFolder;
    }

    public bool UnsavedChanges { get => _unsavedChanges; set => _unsavedChanges = value; }

    // ============================================================ main loop

    public void Run()
    {
        ShowStartupAlerts();

        while (true)
        {
            Header("PERSONAL FINANCE MANAGER");
            Console.WriteLine($"{_manager.Transactions.Count} transactions | {_manager.Budgets.Count} budgets" +
                              (_unsavedChanges ? " | * unsaved changes" : ""));
            Console.WriteLine("------------------------------------------");
            Console.WriteLine(" 1. Add transaction");
            Console.WriteLine(" 2. List transactions (sorted)");
            Console.WriteLine(" 3. Search / filter transactions");
            Console.WriteLine(" 4. Edit transaction");
            Console.WriteLine(" 5. Delete transaction");
            Console.WriteLine(" 6. Undo last delete");
            Console.WriteLine(" 7. Budgets (set / view vs actual)");
            Console.WriteLine(" 8. Financial summary");
            Console.WriteLine(" 9. Reports (chart, CSV export, LINQ vs loop)");
            Console.WriteLine(" S. Save");
            Console.WriteLine(" 0. Save and exit");
            Console.WriteLine(" X. Exit without saving");
            Console.WriteLine("------------------------------------------");
            Console.Write("Select an option: ");

            string choice = (InputHelper.ReadLine() ?? "").ToUpperInvariant();
            Console.WriteLine();

            switch (choice)
            {
                case "1": AddTransaction(); break;
                case "2": ListTransactions(); break;
                case "3": SearchTransactions(); break;
                case "4": EditTransaction(); break;
                case "5": DeleteTransaction(); break;
                case "6": UndoDelete(); break;
                case "7": BudgetMenu(); break;
                case "8": ShowSummary(); break;
                case "9": ReportsMenu(); break;
                case "S": Save(); break;
                case "0":
                    if (Save()) { Console.WriteLine("Goodbye!"); return; }
                    if (InputHelper.Confirm("Save failed. Exit anyway and lose changes?")) return;
                    break;
                case "X":
                    if (!_unsavedChanges || InputHelper.Confirm("You have unsaved changes. Exit without saving?"))
                    {
                        Console.WriteLine("Exited without saving.");
                        return;
                    }
                    break;
                default:
                    WriteError("Invalid option. Please choose from the menu.");
                    break;
            }
            Pause();
        }
    }

    private void ShowStartupAlerts()
    {
        var month = DefaultMonth();
        if (month == null) return;
        var alerts = _manager.GetOverBudgetAlerts(month.Value.Year, month.Value.Month);
        if (alerts.Count == 0) return;

        Console.WriteLine();
        WriteWarning($"Budget alert for {month:yyyy-MM}:");
        foreach (var a in alerts)
            WriteWarning($"  {a.Category}: spent {a.Spent:C} of {a.Limit:C} ({a.PercentUsed:0.0}%) - over by {-a.Remaining:C}");
    }

    // ========================================================= transactions

    private void AddTransaction()
    {
        Header("ADD TRANSACTION");
        Console.WriteLine("(Press Enter on an empty field to cancel.)");
        var v = _manager.Validator;
        int suggested = _manager.NextId();

        int id = InputHelper.Prompt("Transaction ID", s =>
        {
            int value = InputHelper.ParseInt(s);
            v.ValidateId(value, _manager.Transactions);
            return value;
        }, suggested, suggested.ToString());

        DateTime? date = InputHelper.Prompt<DateTime?>($"Date ({InputHelper.DateFormat})", s =>
        {
            var d = InputHelper.ParseDate(s);
            v.ValidateDate(d);
            return d;
        });
        if (date == null) { Console.WriteLine("Cancelled."); return; }

        TransactionType? type = InputHelper.Prompt<TransactionType?>("Type (Income/Expense)", s => InputHelper.ParseType(s));
        if (type == null) { Console.WriteLine("Cancelled."); return; }

        string? category = InputHelper.Prompt($"Category ({string.Join(", ", Categories.ForType(type.Value))})",
            s => v.ValidateCategory(s, type.Value));
        if (category == null) { Console.WriteLine("Cancelled."); return; }

        decimal? amount = InputHelper.Prompt<decimal?>("Amount", s =>
        {
            var a = InputHelper.ParseAmount(s);
            v.ValidateAmount(a);
            return a;
        });
        if (amount == null) { Console.WriteLine("Cancelled."); return; }

        string? description = InputHelper.Prompt("Description", s => v.ValidateDescription(s));
        if (description == null) { Console.WriteLine("Cancelled."); return; }

        var transaction = new Transaction
        {
            TransactionId = id,
            Date = date.Value,
            Type = type.Value,
            Category = category,
            Amount = amount.Value,
            Description = description
        };

        try
        {
            _manager.AddTransaction(transaction);
            _unsavedChanges = true;
            WriteSuccess("Transaction added:");
            PrintTable(new[] { _manager.FindById(id)! });
            WarnIfBudgetExceeded(transaction);
        }
        catch (ArgumentException ex)
        {
            WriteError(ex.Message);
        }
    }

    private void ListTransactions()
    {
        Header("LIST TRANSACTIONS");
        Console.WriteLine("Sort by: 1) Date (oldest first)  2) Date (newest first)  3) Amount (low-high)  4) Amount (high-low)");
        int sort = InputHelper.Prompt("Choice", s =>
        {
            int c = InputHelper.ParseInt(s);
            return c is >= 1 and <= 4 ? c : throw new ArgumentException("Choose 1-4.");
        }, 1, "1");

        var sorted = _manager.GetSorted((SortOption)(sort - 1));
        PrintTable(sorted);
    }

    private void SearchTransactions()
    {
        Header("SEARCH / FILTER");
        Console.WriteLine("Fill in any criteria (press Enter to skip a criterion).");

        var filter = new TransactionFilter
        {
            Keyword = InputHelper.PromptText("Description contains"),
            Category = InputHelper.Prompt<string?>("Category", s =>
                Categories.Normalize(s) ?? throw new ArgumentException($"Unsupported category. Supported: {string.Join(", ", Categories.All)}.")),
            Type = InputHelper.Prompt<TransactionType?>("Type (Income/Expense)", s => InputHelper.ParseType(s)),
            From = InputHelper.Prompt<DateTime?>($"From date ({InputHelper.DateFormat})", s => InputHelper.ParseDate(s)),
            To = InputHelper.Prompt<DateTime?>($"To date ({InputHelper.DateFormat})", s => InputHelper.ParseDate(s))
        };

        if (filter.From > filter.To)
        {
            WriteError("'From' date is after 'To' date - no transactions can match.");
            return;
        }

        var results = _manager.Search(filter);
        PrintTable(results, "No transactions match those criteria.");
        if (results.Count > 0)
        {
            var s = _manager.GetSummary(results);
            Console.WriteLine($"Matches: {results.Count} | Income {s.TotalIncome:C} | Expenses {s.TotalExpenses:C} | Net {s.NetBalance:C}");
        }
    }

    private void EditTransaction()
    {
        Header("EDIT TRANSACTION");
        if (!HasTransactions()) return;

        int? id = InputHelper.Prompt<int?>("Transaction ID to edit", s => InputHelper.ParseInt(s));
        if (id == null) { Console.WriteLine("Cancelled."); return; }

        var existing = _manager.FindById(id.Value);
        if (existing == null) { WriteError($"Transaction {id} was not found."); return; }

        PrintTable(new[] { existing });
        Console.WriteLine("Press Enter to keep the current value shown in [brackets].");
        var v = _manager.Validator;
        var e = existing.Clone();

        e.Date = InputHelper.Prompt("Date", s => { var d = InputHelper.ParseDate(s); v.ValidateDate(d); return d; },
            e.Date, e.Date.ToString(InputHelper.DateFormat));
        e.Type = InputHelper.Prompt("Type", s => InputHelper.ParseType(s), e.Type, e.Type.ToString());
        // Defect D-08: if the type changed, the old category may no longer be allowed,
        // so don't offer it as the default - make the user pick a valid one.
        bool keepCategory = Categories.ForType(e.Type).Contains(e.Category);
        if (!keepCategory)
            WriteWarning($"'{e.Category}' is not allowed for {e.Type}; please choose a new category.");
        string? newCategory = null;
        while (newCategory == null)
        {
            newCategory = InputHelper.Prompt($"Category ({string.Join(", ", Categories.ForType(e.Type))})",
                s => v.ValidateCategory(s, e.Type),
                keepCategory ? e.Category : null,
                keepCategory ? e.Category : null);
        }
        e.Category = newCategory;
        e.Amount = InputHelper.Prompt("Amount", s => { var a = InputHelper.ParseAmount(s); v.ValidateAmount(a); return a; },
            e.Amount, e.Amount.ToString("0.00"));
        e.Description = InputHelper.Prompt("Description", s => v.ValidateDescription(s), e.Description, e.Description)!;

        try
        {
            _manager.UpdateTransaction(e);
            _unsavedChanges = true;
            WriteSuccess("Transaction updated:");
            PrintTable(new[] { _manager.FindById(e.TransactionId)! });
            WarnIfBudgetExceeded(e);
        }
        catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
        {
            // e.g. type changed to Income but category kept as Groceries (BR4)
            WriteError(ex.Message);
            WriteError("No changes were saved.");
        }
    }

    private void DeleteTransaction()
    {
        Header("DELETE TRANSACTION");
        if (!HasTransactions()) return;

        int? id = InputHelper.Prompt<int?>("Transaction ID to delete", s => InputHelper.ParseInt(s));
        if (id == null) { Console.WriteLine("Cancelled."); return; }

        var existing = _manager.FindById(id.Value);
        if (existing == null) { WriteError($"Transaction {id} was not found."); return; }

        PrintTable(new[] { existing });
        if (!InputHelper.Confirm("Delete this transaction?")) { Console.WriteLine("Delete cancelled."); return; }

        _manager.DeleteTransaction(id.Value);
        _unsavedChanges = true;
        WriteSuccess($"Transaction {id} deleted. (Use option 6 to undo.)");
    }

    private void UndoDelete()
    {
        var restored = _manager.UndoLastDelete();
        if (restored == null) { Console.WriteLine("Nothing to undo."); return; }
        _unsavedChanges = true;
        WriteSuccess("Restored:");
        PrintTable(new[] { restored });
    }

    private void WarnIfBudgetExceeded(Transaction t)
    {
        if (t.Type != TransactionType.Expense) return;
        var status = _manager.GetBudgetStatus(t.Date.Year, t.Date.Month)
                             .FirstOrDefault(b => b.Category == t.Category);
        if (status == null) return;
        if (status.IsOverBudget)
            WriteWarning($"ALERT: {t.Category} is over budget for {t.Date:yyyy-MM}: {status.Spent:C} of {status.Limit:C} ({status.PercentUsed:0.0}%).");
        else if (status.IsNearLimit)
            WriteWarning($"Note: {t.Category} has used {status.PercentUsed:0.0}% of its {t.Date:yyyy-MM} budget.");
    }

    // ============================================================== budgets

    private void BudgetMenu()
    {
        Header("BUDGETS");
        Console.WriteLine(" 1. View budget vs actual for a month");
        Console.WriteLine(" 2. Set / update a category budget");
        Console.WriteLine(" 3. Remove a category budget");
        Console.WriteLine(" 0. Back");
        Console.Write("Select an option: ");
        string choice = InputHelper.ReadLine() ?? "";
        Console.WriteLine();

        switch (choice)
        {
            case "1": ShowBudgetStatus(); break;
            case "2": SetBudget(); break;
            case "3": RemoveBudget(); break;
            case "0": case "": break;
            default: WriteError("Invalid option."); break;
        }
    }

    private void ShowBudgetStatus(DateTime? month = null)
    {
        month ??= PromptMonth();
        if (month == null) return;

        var statuses = _manager.GetBudgetStatus(month.Value.Year, month.Value.Month);
        Console.WriteLine($"\nBudget vs actual for {month:yyyy-MM}");
        if (statuses.Count == 0) { Console.WriteLine("No budgets set yet. Use 'Set / update a category budget'."); return; }

        Console.WriteLine($"{"Category",-14} {"Budget",12} {"Spent",12} {"Remaining",12} {"Used",7}  Status");
        Console.WriteLine(new string('-', 72));
        foreach (var s in statuses)
        {
            string line = $"{s.Category,-14} {s.Limit,12:C} {s.Spent,12:C} {s.Remaining,12:C} {s.PercentUsed,6:0.0}%  {s.StatusLabel}";
            if (s.IsOverBudget) WriteWarning(line); else Console.WriteLine(line);
        }

        int over = statuses.Count(s => s.IsOverBudget);
        if (over > 0) WriteWarning($"\n{over} categor{(over == 1 ? "y is" : "ies are")} over budget!");
    }

    private void SetBudget()
    {
        Console.WriteLine($"Expense categories: {string.Join(", ", Categories.Expense)}");
        string? category = InputHelper.Prompt<string?>("Category", s =>
        {
            _manager.Validator.ValidateBudget(s, 1m); // category check only
            return Categories.Normalize(s);
        });
        if (category == null) { Console.WriteLine("Cancelled."); return; }

        string? current = _manager.Budgets.TryGetValue(category, out var b) ? b.MonthlyLimit.ToString("0.00") : null;
        decimal? limit = InputHelper.Prompt<decimal?>("Monthly limit", s =>
        {
            var a = InputHelper.ParseAmount(s);
            _manager.Validator.ValidateBudget(category, a);
            return a;
        }, current == null ? null : b!.MonthlyLimit, current);
        if (limit == null) { Console.WriteLine("Cancelled."); return; }

        try
        {
            _manager.SetBudget(category, limit.Value);
            _unsavedChanges = true;
            WriteSuccess($"Budget for {category} set to {limit:C} per month.");
            var month = DefaultMonth();
            if (month != null) ShowBudgetStatus(month);
        }
        catch (ArgumentException ex) { WriteError(ex.Message); }
    }

    private void RemoveBudget()
    {
        if (_manager.Budgets.Count == 0) { Console.WriteLine("No budgets to remove."); return; }
        Console.WriteLine($"Current budgets: {string.Join(", ", _manager.Budgets.Keys)}");
        string? category = InputHelper.PromptText("Category to remove");
        if (string.IsNullOrEmpty(category)) { Console.WriteLine("Cancelled."); return; }

        if (_manager.RemoveBudget(category)) { _unsavedChanges = true; WriteSuccess($"Budget for {category} removed."); }
        else WriteError($"No budget found for '{category}'.");
    }

    // ============================================================== summary

    private void ShowSummary()
    {
        Header("FINANCIAL SUMMARY");
        if (!HasTransactions()) return;

        DateTime? month = InputHelper.Prompt<DateTime?>("Month (yyyy-MM, Enter for all time)", s => InputHelper.ParseMonth(s));
        var subset = month == null
            ? _manager.Transactions.ToList()
            : _manager.GetTransactionsForMonth(month.Value.Year, month.Value.Month);

        Console.WriteLine($"\nPeriod: {(month == null ? "All time" : month.Value.ToString("yyyy-MM"))}");
        if (subset.Count == 0) { Console.WriteLine("No transactions in that period."); return; }

        var s = _manager.GetSummary(subset);
        Console.WriteLine("------------------------------------------");
        Console.WriteLine($"Transactions     : {s.TransactionCount}");
        Console.WriteLine($"Total income     : {s.TotalIncome,12:C}");
        Console.WriteLine($"Total expenses   : {s.TotalExpenses,12:C}");
        Console.WriteLine($"Net balance      : {s.NetBalance,12:C}");
        Console.WriteLine($"Average expense  : {s.AverageExpense,12:C}");
        if (s.LargestExpense != null)
            Console.WriteLine($"Largest expense  : {s.LargestExpense.Amount,12:C}  ({s.LargestExpense.Description}, #{s.LargestExpense.TransactionId})");
        Console.WriteLine("------------------------------------------");

        Console.WriteLine("\nExpenses by category (LINQ GroupBy):");
        var groups = _manager.GetExpensesByCategory(subset);
        if (groups.Count == 0) Console.WriteLine("  (no expenses)");
        foreach (var g in groups)
        {
            decimal pct = s.TotalExpenses == 0 ? 0 : Math.Round(g.Total / s.TotalExpenses * 100, 1);
            Console.WriteLine($"  {g.Category,-14} {g.Count,3} item(s) {g.Total,12:C}  {pct,5}%");
        }
    }

    // ============================================================== reports

    private void ReportsMenu()
    {
        Header("REPORTS");
        Console.WriteLine(" 1. Text spending chart for a month");
        Console.WriteLine(" 2. Export monthly summary to CSV");
        Console.WriteLine(" 3. Totals by month");
        Console.WriteLine(" 4. Compare LINQ vs loop results");
        Console.WriteLine(" 0. Back");
        Console.Write("Select an option: ");
        string choice = InputHelper.ReadLine() ?? "";
        Console.WriteLine();

        switch (choice)
        {
            case "1": ShowChart(); break;
            case "2": ExportCsv(); break;
            case "3": ShowMonthlyTotals(); break;
            case "4": CompareLinqAndLoop(); break;
            case "0": case "": break;
            default: WriteError("Invalid option."); break;
        }
    }

    private void ShowChart()
    {
        var month = PromptMonth();
        if (month == null) return;
        var totals = _manager.GetExpensesByCategory(_manager.GetTransactionsForMonth(month.Value.Year, month.Value.Month));
        Console.WriteLine($"\nSpending by category - {month:yyyy-MM}\n");
        Console.WriteLine(ReportService.BuildSpendingChart(totals, _manager.Budgets));
    }

    private void ExportCsv()
    {
        var month = PromptMonth();
        if (month == null) return;
        try
        {
            string path = ReportService.ExportMonthlyCsv(_manager, month.Value.Year, month.Value.Month, _exportFolder);
            WriteSuccess($"Exported to {path}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            WriteError($"Export failed: {ex.Message}");
        }
    }

    private void ShowMonthlyTotals()
    {
        var months = _manager.GetAvailableMonths();
        if (months.Count == 0) { Console.WriteLine("No transactions yet."); return; }

        Console.WriteLine($"{"Month",-8} {"Income",12} {"Expenses",12} {"Net",12}");
        Console.WriteLine(new string('-', 47));
        foreach (var m in months.OrderBy(m => m))
        {
            var s = _manager.GetSummary(_manager.GetTransactionsForMonth(m.Year, m.Month));
            Console.WriteLine($"{m:yyyy-MM}  {s.TotalIncome,12:C} {s.TotalExpenses,12:C} {s.NetBalance,12:C}");
        }
    }

    private void CompareLinqAndLoop()
    {
        var linq = _manager.GetExpensesByCategory();
        var loop = ReportService.ExpensesByCategoryLoop(_manager.Transactions);
        decimal linqTotal = _manager.CalculateExpenses();
        decimal loopTotal = ReportService.TotalExpensesLoop(_manager.Transactions);

        Console.WriteLine("Expenses grouped by category: LINQ GroupBy vs foreach + Dictionary\n");
        Console.WriteLine($"{"Category",-14} {"LINQ",12} {"Loop",12}  Match");
        Console.WriteLine(new string('-', 48));
        var names = linq.Select(c => c.Category).Union(loop.Select(c => c.Category));
        foreach (var n in names)
        {
            decimal a = linq.FirstOrDefault(c => c.Category == n)?.Total ?? 0;
            decimal b = loop.FirstOrDefault(c => c.Category == n)?.Total ?? 0;
            Console.WriteLine($"{n,-14} {a,12:C} {b,12:C}  {(a == b ? "yes" : "NO")}");
        }
        Console.WriteLine(new string('-', 48));
        Console.WriteLine($"{"Total",-14} {linqTotal,12:C} {loopTotal,12:C}  {(linqTotal == loopTotal ? "yes" : "NO")}");

        bool same = linq.SequenceEqual(loop);
        Console.WriteLine($"\nSame categories, counts, totals and order: {(same ? "YES" : "NO")}");
        Console.WriteLine("LINQ: 5 chained lines, declarative. Loop: ~25 lines with manual dictionary bookkeeping and sorting.");
    }

    // ============================================================ persistence

    public bool Save()
    {
        bool ok = _storage.Save(_manager.Transactions, _manager.Budgets.Values, out string message);
        if (ok) { _unsavedChanges = false; WriteSuccess(message); }
        else WriteError(message);
        return ok;
    }

    // =============================================================== helpers

    private DateTime? DefaultMonth()
    {
        var months = _manager.GetAvailableMonths();
        var today = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        if (months.Contains(today)) return today;
        return months.Count > 0 ? months[0] : null;
    }

    private DateTime? PromptMonth()
    {
        var def = DefaultMonth() ?? new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        var months = _manager.GetAvailableMonths();
        if (months.Count > 0)
            Console.WriteLine($"Months with data: {string.Join(", ", months.Select(m => m.ToString("yyyy-MM")))}");
        return InputHelper.Prompt<DateTime?>("Month (yyyy-MM)", s => InputHelper.ParseMonth(s), def, def.ToString("yyyy-MM"));
    }

    private bool HasTransactions()
    {
        if (_manager.Transactions.Count > 0) return true;
        Console.WriteLine("There are no transactions yet. Use option 1 to add one.");
        return false;
    }

    public static void PrintTable(IEnumerable<Transaction> transactions, string emptyMessage = "No transactions to display.")
    {
        var list = transactions.ToList();
        if (list.Count == 0) { Console.WriteLine(emptyMessage); return; }

        Console.WriteLine($"{"ID",4} | {"Date",-10} | {"Type",-7} | {"Category",-14} | {"Amount",12} | Description");
        Console.WriteLine(new string('-', 84));
        foreach (var t in list) Console.WriteLine(t);
        Console.WriteLine($"({list.Count} transaction{(list.Count == 1 ? "" : "s")})");
    }

    private static void Header(string title)
    {
        if (!Console.IsOutputRedirected)
        {
            try { Console.Clear(); } catch (IOException) { /* no real console attached */ }
        }
        Console.WriteLine();
        Console.WriteLine("==========================================");
        Console.WriteLine($" {title}");
        Console.WriteLine("==========================================");
    }

    private static void Pause()
    {
        Console.Write("\nPress Enter to continue...");
        InputHelper.ReadLine();
    }

    public static void WriteError(string message) => WriteColored($"Error: {message}", ConsoleColor.Red);
    public static void WriteWarning(string message) => WriteColored(message, ConsoleColor.Yellow);
    public static void WriteSuccess(string message) => WriteColored(message, ConsoleColor.Green);

    private static void WriteColored(string message, ConsoleColor color)
    {
        var old = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.WriteLine(message);
        Console.ForegroundColor = old;
    }
}
