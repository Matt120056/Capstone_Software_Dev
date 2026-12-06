namespace PersonalFinanceManager.Models;

/// <summary>Total spending for one category (result of a LINQ GroupBy).</summary>
public record CategoryTotal(string Category, int Count, decimal Total);

/// <summary>Budget versus actual spending for one category in one month.</summary>
public record BudgetStatus(string Category, decimal Limit, decimal Spent)
{
    public decimal Remaining => Limit - Spent;
    public decimal PercentUsed => Limit == 0 ? 0 : Math.Round(Spent / Limit * 100m, 1);
    public bool IsOverBudget => Spent > Limit;
    /// <summary>At or above 90% of the limit but not over it.</summary>
    public bool IsNearLimit => !IsOverBudget && Spent >= Limit * 0.9m;

    public string StatusLabel =>
        IsOverBudget ? "OVER BUDGET" : IsNearLimit ? "Near limit" : "OK";
}

/// <summary>Income/expense/net figures for a set of transactions.</summary>
public record FinancialSummary(
    decimal TotalIncome,
    decimal TotalExpenses,
    decimal NetBalance,
    int TransactionCount,
    decimal AverageExpense,
    Transaction? LargestExpense);
