namespace PersonalFinanceManager.Services;

/// <summary>
/// Thrown when input breaks one of the documented business rules (BR1–BR7).
/// Inherits ArgumentException so callers can catch it as bad input.
/// </summary>
public class BusinessRuleException : ArgumentException
{
    /// <summary>Rule identifier, e.g. "BR1". See docs/01-Requirements.md.</summary>
    public string RuleId { get; }

    public BusinessRuleException(string ruleId, string message)
        : base($"[{ruleId}] {message}")
    {
        RuleId = ruleId;
    }
}
