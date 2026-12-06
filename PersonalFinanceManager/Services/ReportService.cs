using System.Globalization;
using System.Text;
using PersonalFinanceManager.Models;

namespace PersonalFinanceManager.Services;

/// <summary>
/// Reporting helpers: loop-based versions of LINQ queries (for comparison),
/// the text spending chart and the monthly CSV export (stretch goal).
/// </summary>
public static class ReportService
{
    // ----------------------------------------------------- loop vs LINQ

    /// <summary>
    /// Loop-based equivalent of FinanceManager.GetExpensesByCategory (LINQ GroupBy).
    /// Used to show that both approaches give the same answer.
    /// </summary>
    public static List<CategoryTotal> ExpensesByCategoryLoop(IEnumerable<Transaction> transactions)
    {
        var totals = new Dictionary<string, decimal>();
        var counts = new Dictionary<string, int>();

        foreach (var t in transactions)
        {
            if (t.Type != TransactionType.Expense) continue;

            if (!totals.ContainsKey(t.Category))
            {
                totals[t.Category] = 0m;
                counts[t.Category] = 0;
            }
            totals[t.Category] += t.Amount;
            counts[t.Category]++;
        }

        var result = new List<CategoryTotal>();
        foreach (var pair in totals)
            result.Add(new CategoryTotal(pair.Key, counts[pair.Key], pair.Value));

        // Same ordering rule as the LINQ version: total desc, then name asc.
        result.Sort((a, b) =>
        {
            int byTotal = b.Total.CompareTo(a.Total);
            return byTotal != 0 ? byTotal : string.CompareOrdinal(a.Category, b.Category);
        });
        return result;
    }

    /// <summary>Loop-based equivalent of the LINQ Where + Sum for total expenses.</summary>
    public static decimal TotalExpensesLoop(IEnumerable<Transaction> transactions)
    {
        decimal total = 0m;
        foreach (var t in transactions)
            if (t.Type == TransactionType.Expense)
                total += t.Amount;
        return total;
    }

    // ------------------------------------------------------- text chart

    /// <summary>
    /// Horizontal bar chart of spending per category. When a budget exists, a '|'
    /// marks the limit and '!' fills the part of the bar that is over budget.
    /// </summary>
    public static string BuildSpendingChart(IReadOnlyList<CategoryTotal> totals,
                                            IReadOnlyDictionary<string, Budget> budgets,
                                            int width = 40)
    {
        if (totals.Count == 0) return "(no expenses for this period)";

        decimal max = totals.Max(t => t.Total);
        foreach (var b in budgets.Values) max = Math.Max(max, b.MonthlyLimit);
        if (max <= 0) max = 1;

        var sb = new StringBuilder();
        foreach (var t in totals)
        {
            int barLen = (int)Math.Round(t.Total / max * width);
            int limitPos = budgets.TryGetValue(t.Category, out var budget)
                ? (int)Math.Round(budget.MonthlyLimit / max * width)
                : -1;

            var bar = new char[width + 1];
            for (int i = 0; i <= width; i++)
            {
                if (i < barLen) bar[i] = (limitPos >= 0 && i >= limitPos) ? '!' : '#';
                else bar[i] = ' ';
            }
            if (limitPos >= 0 && limitPos <= width && bar[limitPos] == ' ') bar[limitPos] = '|';

            sb.AppendLine($"{t.Category,-14} {new string(bar)} {t.Total,10:C}");
        }
        sb.Append("Legend: # spent   | budget limit   ! over budget");
        return sb.ToString();
    }

    // -------------------------------------------------------- CSV export

    /// <summary>Builds the monthly summary CSV (invariant culture so it opens the same everywhere).</summary>
    public static string BuildMonthlyCsv(FinanceManager manager, int year, int month)
    {
        var inv = CultureInfo.InvariantCulture;
        var monthTx = manager.GetTransactionsForMonth(year, month);
        var summary = manager.GetSummary(monthTx);
        var byCategory = manager.GetExpensesByCategory(monthTx);
        var budgets = manager.GetBudgetStatus(year, month).ToDictionary(b => b.Category);

        var sb = new StringBuilder();
        sb.AppendLine($"Monthly Summary,{year:0000}-{month:00}");
        sb.AppendLine($"Total Income,{summary.TotalIncome.ToString("0.00", inv)}");
        sb.AppendLine($"Total Expenses,{summary.TotalExpenses.ToString("0.00", inv)}");
        sb.AppendLine($"Net Balance,{summary.NetBalance.ToString("0.00", inv)}");
        sb.AppendLine();
        sb.AppendLine("Category,Transactions,Spent,Budget,Remaining,Status");

        var categories = byCategory.Select(c => c.Category)
                                   .Union(budgets.Keys)
                                   .OrderBy(c => c);
        foreach (var cat in categories)
        {
            var spent = byCategory.FirstOrDefault(c => c.Category == cat);
            budgets.TryGetValue(cat, out var b);
            decimal spentAmt = spent?.Total ?? 0m;
            sb.AppendLine(string.Join(",",
                Csv(cat),
                (spent?.Count ?? 0).ToString(inv),
                spentAmt.ToString("0.00", inv),
                b?.Limit.ToString("0.00", inv) ?? "",
                b?.Remaining.ToString("0.00", inv) ?? "",
                b?.StatusLabel ?? "No budget"));
        }
        return sb.ToString();
    }

    public static string ExportMonthlyCsv(FinanceManager manager, int year, int month, string folder)
    {
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, $"summary-{year:0000}-{month:00}.csv");
        File.WriteAllText(path, BuildMonthlyCsv(manager, year, month));
        return path;
    }

    /// <summary>Quotes a CSV field and neutralises spreadsheet formula injection.</summary>
    public static string Csv(string value)
    {
        value ??= "";
        if (value.Length > 0 && "=+-@".Contains(value[0])) value = "'" + value;
        bool needsQuotes = value.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0;
        return needsQuotes ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }
}
