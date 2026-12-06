namespace PersonalFinanceManager.Models;

/// <summary>
/// The fixed set of supported categories.
///
/// Why arrays: the category list is fixed at compile time, never grows or
/// shrinks at runtime, and is only read/iterated, so a fixed-size array is the
/// simplest correct structure (a List would imply the set can change).
/// </summary>
public static class Categories
{
    /// <summary>Categories allowed for Expense transactions (and budgets).</summary>
    public static readonly string[] Expense =
    {
        "Housing", "Groceries", "Transportation", "Entertainment",
        "Utilities", "Healthcare", "Other"
    };

    /// <summary>Categories allowed for Income transactions.</summary>
    public static readonly string[] Income = { "Salary", "Other" };

    /// <summary>Every supported category (distinct, in display order).</summary>
    public static readonly string[] All = Expense.Concat(Income).Distinct().ToArray();

    public static string[] ForType(TransactionType type) =>
        type == TransactionType.Income ? Income : Expense;

    /// <summary>
    /// Returns the canonical spelling of a category (e.g. "groceries" -> "Groceries"),
    /// or null if it is not supported.
    /// </summary>
    public static string? Normalize(string? category)
    {
        if (string.IsNullOrWhiteSpace(category)) return null;
        string trimmed = category.Trim();
        return All.FirstOrDefault(c => c.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
    }
}
