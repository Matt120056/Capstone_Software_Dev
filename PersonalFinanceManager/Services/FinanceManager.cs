using PersonalFinanceManager.Models;

namespace PersonalFinanceManager.Services;

/// <summary>Search criteria; any null field is ignored (criteria are combined with AND).</summary>
public class TransactionFilter
{
    public string? Keyword { get; set; }
    public string? Category { get; set; }
    public TransactionType? Type { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public enum SortOption
{
    DateAscending,
    DateDescending,
    AmountAscending,
    AmountDescending
}

/// <summary>
/// Business operations: CRUD, LINQ queries and budget tracking.
/// Contains no Console calls so it can be tested directly.
///
/// Data structure choices
///  - List&lt;Transaction&gt;: ordered, growable collection of domain objects; supports
///    add/remove and is the natural source for LINQ queries.
///  - Dictionary&lt;string, Budget&gt;: one budget per category with O(1) lookup by
///    category name (case-insensitive key) and automatic "replace" when a budget is reset.
///  - Stack&lt;Transaction&gt;: deleted transactions are pushed so the user can undo the
///    most recent deletion first (last-in, first-out) — a mitigation for the
///    "accidental deletion" risk in the risk register.
///  - string[] (Categories): fixed, read-only category list.
/// </summary>
public class FinanceManager
{
    public const int MaxUndo = 10;

    private List<Transaction> _transactions = new();
    private Dictionary<string, Budget> _budgets = new(StringComparer.OrdinalIgnoreCase);
    private readonly Stack<Transaction> _deleted = new();
    private readonly TransactionValidator _validator;

    public FinanceManager(TransactionValidator? validator = null)
    {
        _validator = validator ?? new TransactionValidator();
    }

    public TransactionValidator Validator => _validator;
    public IReadOnlyList<Transaction> Transactions => _transactions;
    public IReadOnlyDictionary<string, Budget> Budgets => _budgets;
    public bool CanUndo => _deleted.Count > 0;

    // ---------------------------------------------------------------- loading

    /// <summary>
    /// Replaces current data. Records that break a business rule or duplicate an
    /// ID are skipped (not silently "fixed") and counted so the UI can warn the user.
    /// </summary>
    /// <returns>Number of transactions + budgets that were skipped.</returns>
    public int LoadData(IEnumerable<Transaction>? transactions, IEnumerable<Budget>? budgets)
    {
        int skipped = 0;
        _transactions = new List<Transaction>();
        _budgets = new Dictionary<string, Budget>(StringComparer.OrdinalIgnoreCase);
        _deleted.Clear();

        foreach (var t in transactions ?? Enumerable.Empty<Transaction>())
        {
            try
            {
                if (t == null) { skipped++; continue; }
                var copy = t.Clone();
                _validator.Validate(copy, _transactions);
                _transactions.Add(copy);
            }
            catch (ArgumentException) { skipped++; }
        }

        foreach (var b in budgets ?? Enumerable.Empty<Budget>())
        {
            try
            {
                if (b == null) { skipped++; continue; }
                SetBudget(b.Category, b.MonthlyLimit);
            }
            catch (ArgumentException) { skipped++; }
        }

        return skipped;
    }

    // ------------------------------------------------------------------- CRUD

    public int NextId() => _transactions.Count == 0 ? 1 : _transactions.Max(t => t.TransactionId) + 1;

    public Transaction? FindById(int id) => _transactions.FirstOrDefault(t => t.TransactionId == id);

    /// <exception cref="BusinessRuleException">If any rule BR1–BR5 is broken.</exception>
    public void AddTransaction(Transaction transaction)
    {
        var copy = transaction.Clone();
        _validator.Validate(copy, _transactions);
        _transactions.Add(copy);
    }

    /// <summary>Replaces the transaction with the same ID after validating the new values.</summary>
    /// <exception cref="KeyNotFoundException">If no transaction has that ID.</exception>
    public void UpdateTransaction(Transaction updated)
    {
        int index = _transactions.FindIndex(t => t.TransactionId == updated.TransactionId);
        if (index < 0)
            throw new KeyNotFoundException($"Transaction {updated.TransactionId} was not found.");

        var copy = updated.Clone();
        _validator.Validate(copy, _transactions, ignoreId: updated.TransactionId);
        _transactions[index] = copy;
    }

    /// <returns>True if a transaction was removed.</returns>
    public bool DeleteTransaction(int id)
    {
        var existing = FindById(id);
        if (existing == null) return false;

        _transactions.Remove(existing);
        _deleted.Push(existing);
        TrimUndoHistory();
        return true;
    }

    /// <summary>Restores the most recently deleted transaction, if any.</summary>
    /// <returns>The restored transaction, or null if nothing could be restored.</returns>
    public Transaction? UndoLastDelete()
    {
        while (_deleted.Count > 0)
        {
            var t = _deleted.Pop();
            // Skip if the ID was reused by a new transaction after the delete.
            if (FindById(t.TransactionId) == null)
            {
                _transactions.Add(t);
                return t;
            }
        }
        return null;
    }

    private void TrimUndoHistory()
    {
        if (_deleted.Count <= MaxUndo) return;
        // Keep only the newest MaxUndo items (Stack enumerates newest first).
        var keep = _deleted.Take(MaxUndo).Reverse().ToList();
        _deleted.Clear();
        foreach (var t in keep) _deleted.Push(t);
    }

    // ----------------------------------------------------------- LINQ queries

    /// <summary>LINQ Q1 — Where: combines every non-null filter criterion.</summary>
    public List<Transaction> Search(TransactionFilter filter)
    {
        IEnumerable<Transaction> query = _transactions;

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
            query = query.Where(t => t.Description.Contains(filter.Keyword.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(filter.Category))
            query = query.Where(t => t.Category.Equals(filter.Category.Trim(), StringComparison.OrdinalIgnoreCase));
        if (filter.Type.HasValue)
            query = query.Where(t => t.Type == filter.Type.Value);
        if (filter.From.HasValue)
            query = query.Where(t => t.Date.Date >= filter.From.Value.Date);
        if (filter.To.HasValue)
            query = query.Where(t => t.Date.Date <= filter.To.Value.Date);

        return query.OrderBy(t => t.Date).ThenBy(t => t.TransactionId).ToList();
    }

    /// <summary>LINQ Q2 — OrderBy / OrderByDescending with a stable tie-break on ID.</summary>
    public static List<Transaction> Sort(IEnumerable<Transaction> source, SortOption option) => option switch
    {
        SortOption.DateAscending => source.OrderBy(t => t.Date).ThenBy(t => t.TransactionId).ToList(),
        SortOption.DateDescending => source.OrderByDescending(t => t.Date).ThenBy(t => t.TransactionId).ToList(),
        SortOption.AmountAscending => source.OrderBy(t => t.Amount).ThenBy(t => t.TransactionId).ToList(),
        SortOption.AmountDescending => source.OrderByDescending(t => t.Amount).ThenBy(t => t.TransactionId).ToList(),
        _ => source.ToList()
    };

    public List<Transaction> GetSorted(SortOption option) => Sort(_transactions, option);

    /// <summary>LINQ Q3 — Sum / Count / Average / Max aggregations.</summary>
    public FinancialSummary GetSummary(IEnumerable<Transaction>? subset = null)
    {
        var source = (subset ?? _transactions).ToList();
        var expenses = source.Where(t => t.Type == TransactionType.Expense).ToList();

        decimal income = source.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        decimal spent = expenses.Sum(t => t.Amount);
        decimal average = expenses.Count == 0 ? 0 : Math.Round(expenses.Average(t => t.Amount), 2);
        var largest = expenses.OrderByDescending(t => t.Amount).ThenBy(t => t.TransactionId).FirstOrDefault();

        return new FinancialSummary(income, spent, income - spent, source.Count, average, largest);
    }

    public decimal CalculateIncome() => GetSummary().TotalIncome;
    public decimal CalculateExpenses() => GetSummary().TotalExpenses;
    public decimal CalculateBalance() => GetSummary().NetBalance;

    /// <summary>LINQ Q4 — GroupBy + Select: expense totals per category, largest first.</summary>
    public List<CategoryTotal> GetExpensesByCategory(IEnumerable<Transaction>? subset = null)
    {
        return (subset ?? _transactions)
            .Where(t => t.Type == TransactionType.Expense)
            .GroupBy(t => t.Category)
            .Select(g => new CategoryTotal(g.Key, g.Count(), g.Sum(t => t.Amount)))
            .OrderByDescending(c => c.Total)
            .ThenBy(c => c.Category)
            .ToList();
    }

    /// <summary>LINQ Q5 — Select + Distinct: months that contain data (newest first).</summary>
    public List<DateTime> GetAvailableMonths()
    {
        return _transactions
            .Select(t => new DateTime(t.Date.Year, t.Date.Month, 1))
            .Distinct()
            .OrderByDescending(m => m)
            .ToList();
    }

    public List<Transaction> GetTransactionsForMonth(int year, int month) =>
        _transactions.Where(t => t.Date.Year == year && t.Date.Month == month)
                     .OrderBy(t => t.Date).ThenBy(t => t.TransactionId).ToList();

    // ---------------------------------------------------------------- budgets

    public void SetBudget(string category, decimal limit)
    {
        string canonical = _validator.ValidateBudget(category, limit);
        _budgets[canonical] = new Budget { Category = canonical, MonthlyLimit = limit };
    }

    public bool RemoveBudget(string category) => _budgets.Remove(category?.Trim() ?? "");

    /// <summary>
    /// LINQ Q6 — Budget vs actual for one month (BR7: only expenses in that month count).
    /// </summary>
    public List<BudgetStatus> GetBudgetStatus(int year, int month)
    {
        var spentByCategory = GetExpensesByCategory(GetTransactionsForMonth(year, month))
            .ToDictionary(c => c.Category, c => c.Total, StringComparer.OrdinalIgnoreCase);

        return _budgets.Values
            .Select(b => new BudgetStatus(
                b.Category,
                b.MonthlyLimit,
                spentByCategory.TryGetValue(b.Category, out var spent) ? spent : 0m))
            .OrderByDescending(s => s.PercentUsed)
            .ThenBy(s => s.Category)
            .ToList();
    }

    public List<BudgetStatus> GetOverBudgetAlerts(int year, int month) =>
        GetBudgetStatus(year, month).Where(s => s.IsOverBudget).ToList();
}
