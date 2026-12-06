namespace PersonalFinanceManager.Models;

/// <summary>
/// A single synthetic income or expense record.
/// </summary>
public class Transaction
{
    public int TransactionId { get; set; }
    public DateTime Date { get; set; }
    public TransactionType Type { get; set; }
    public string Category { get; set; } = "";
    public decimal Amount { get; set; }
    public string Description { get; set; } = "";

    public Transaction() { }

    /// <summary>Returns an independent copy (used for edit previews and undo).</summary>
    public Transaction Clone() => new()
    {
        TransactionId = TransactionId,
        Date = Date,
        Type = Type,
        Category = Category,
        Amount = Amount,
        Description = Description
    };

    public override string ToString() =>
        $"{TransactionId,4} | {Date:yyyy-MM-dd} | {Type,-7} | {Category,-14} | {Amount,12:C} | {Description}";
}
