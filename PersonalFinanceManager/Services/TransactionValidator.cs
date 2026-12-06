using PersonalFinanceManager.Models;

namespace PersonalFinanceManager.Services;

/// <summary>
/// Central place for the documented business rules, so the console UI,
/// the JSON loader and the tests all enforce exactly the same limits.
///
///   BR1  Amount must be &gt; 0 and &lt;= 1,000,000.00 with at most 2 decimal places.
///   BR2  Transaction ID must be a positive integer and unique.
///   BR3  Date must be between 2000-01-01 and today (no future-dated records).
///   BR4  Category must be supported AND allowed for the transaction type
///        (e.g. "Salary" is income-only, "Groceries" is expense-only).
///   BR5  Description is required, 1–100 characters.
///   BR6  Budgets: expense category only, limit &gt; 0 and &lt;= 1,000,000.00.
///   BR7  Only Expense transactions in the same calendar month count against a budget.
///        (Enforced in FinanceManager.GetBudgetStatus, not here.)
/// </summary>
public class TransactionValidator
{
    public const decimal MaxAmount = 1_000_000.00m;
    public const int MaxDescriptionLength = 100;
    public static readonly DateTime MinDate = new(2000, 1, 1);

    private readonly Func<DateTime> _today;

    /// <param name="today">Clock used for the "no future dates" rule. Injected so tests are repeatable.</param>
    public TransactionValidator(Func<DateTime>? today = null)
    {
        _today = today ?? (() => DateTime.Today);
    }

    public DateTime Today => _today().Date;

    public void ValidateAmount(decimal amount)
    {
        if (amount <= 0)
            throw new BusinessRuleException("BR1", "Amount must be greater than zero.");
        if (amount > MaxAmount)
            throw new BusinessRuleException("BR1", $"Amount cannot exceed {MaxAmount:C}.");
        if (decimal.Round(amount, 2) != amount)
            throw new BusinessRuleException("BR1", "Amount can have at most 2 decimal places.");
    }

    public void ValidateId(int id, IEnumerable<Transaction> existing, int? ignoreId = null)
    {
        if (id <= 0)
            throw new BusinessRuleException("BR2", "Transaction ID must be a positive whole number.");
        if (existing.Any(t => t.TransactionId == id && t.TransactionId != ignoreId))
            throw new BusinessRuleException("BR2", $"Transaction ID {id} already exists.");
    }

    public void ValidateDate(DateTime date)
    {
        if (date.Date < MinDate)
            throw new BusinessRuleException("BR3", $"Date cannot be earlier than {MinDate:yyyy-MM-dd}.");
        if (date.Date > Today)
            throw new BusinessRuleException("BR3", $"Date cannot be in the future (today is {Today:yyyy-MM-dd}).");
    }

    /// <summary>Validates and returns the canonical category spelling.</summary>
    public string ValidateCategory(string? category, TransactionType type)
    {
        string? canonical = Categories.Normalize(category);
        if (canonical == null)
            throw new BusinessRuleException("BR4",
                $"Unsupported category '{category}'. Supported: {string.Join(", ", Categories.All)}.");
        if (!Categories.ForType(type).Contains(canonical))
            throw new BusinessRuleException("BR4",
                $"Category '{canonical}' cannot be used for {type}. Allowed: {string.Join(", ", Categories.ForType(type))}.");
        return canonical;
    }

    public string ValidateDescription(string? description)
    {
        string trimmed = (description ?? "").Trim();
        if (trimmed.Length == 0)
            throw new BusinessRuleException("BR5", "Description is required.");
        if (trimmed.Length > MaxDescriptionLength)
            throw new BusinessRuleException("BR5", $"Description cannot exceed {MaxDescriptionLength} characters.");
        return trimmed;
    }

    public void ValidateType(TransactionType type)
    {
        if (!Enum.IsDefined(type))
            throw new BusinessRuleException("BR4", "Type must be Income or Expense.");
    }

    /// <summary>
    /// Validates every field and normalises category/description in place.
    /// </summary>
    public void Validate(Transaction t, IEnumerable<Transaction> existing, int? ignoreId = null)
    {
        ArgumentNullException.ThrowIfNull(t);
        ValidateId(t.TransactionId, existing, ignoreId);
        ValidateType(t.Type);
        ValidateDate(t.Date);
        t.Category = ValidateCategory(t.Category, t.Type);
        ValidateAmount(t.Amount);
        t.Description = ValidateDescription(t.Description);
    }

    /// <summary>Validates a budget and returns the canonical category spelling.</summary>
    public string ValidateBudget(string? category, decimal limit)
    {
        string? canonical = Categories.Normalize(category);
        if (canonical == null || !Categories.Expense.Contains(canonical))
            throw new BusinessRuleException("BR6",
                $"Budgets can only be set for expense categories: {string.Join(", ", Categories.Expense)}.");
        if (limit <= 0)
            throw new BusinessRuleException("BR6", "Budget limit must be greater than zero.");
        if (limit > MaxAmount)
            throw new BusinessRuleException("BR6", $"Budget limit cannot exceed {MaxAmount:C}.");
        if (decimal.Round(limit, 2) != limit)
            throw new BusinessRuleException("BR6", "Budget limit can have at most 2 decimal places.");
        return canonical;
    }
}
