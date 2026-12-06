namespace PersonalFinanceManager.Models;

/// <summary>
/// A monthly spending limit for one expense category.
/// </summary>
public class Budget
{
    public string Category { get; set; } = "";
    public decimal MonthlyLimit { get; set; }

    public Budget() { }
}
