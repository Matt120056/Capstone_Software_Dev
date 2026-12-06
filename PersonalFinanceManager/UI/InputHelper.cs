using System.Globalization;
using PersonalFinanceManager.Models;

namespace PersonalFinanceManager.UI;

/// <summary>Thrown when standard input closes (e.g. end of a scripted demo).</summary>
public class EndOfInputException : Exception { }

/// <summary>
/// Console input helpers. Every prompt re-asks on bad input; pressing Enter on an
/// empty line cancels (returns null) or keeps the shown default value.
/// </summary>
public static class InputHelper
{
    public const string DateFormat = "yyyy-MM-dd";

    public static string? ReadLine()
    {
        string? line = Console.ReadLine();
        if (line == null) throw new EndOfInputException();
        if (Console.IsInputRedirected) Console.WriteLine(line); // echo for transcripts
        return line.Trim();
    }

    /// <summary>Returns the text, or <paramref name="defaultValue"/> when the line is blank.</summary>
    public static string? PromptText(string label, string? defaultValue = null)
    {
        Console.Write(defaultValue == null ? $"{label}: " : $"{label} [{defaultValue}]: ");
        string? input = ReadLine();
        return string.IsNullOrEmpty(input) ? defaultValue : input;
    }

    /// <summary>
    /// Generic prompt loop: <paramref name="parse"/> returns the value or throws
    /// ArgumentException/FormatException with a message to show.
    /// Blank input returns <paramref name="defaultValue"/> (null = cancel).
    /// </summary>
    public static T? Prompt<T>(string label, Func<string, T> parse, T? defaultValue = default, string? defaultDisplay = null)
    {
        while (true)
        {
            Console.Write(defaultDisplay == null ? $"{label}: " : $"{label} [{defaultDisplay}]: ");
            string? input = ReadLine();
            if (string.IsNullOrEmpty(input)) return defaultValue;

            try
            {
                return parse(input);
            }
            catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
            {
                ConsoleUI.WriteError(ex.Message);
            }
        }
    }

    public static int ParseInt(string s) =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v)
            ? v : throw new FormatException("Please enter a whole number.");

    /// <summary>Accepts "45", "45.50" or "$1,200.00". Culture-invariant so '.' is always the decimal point.</summary>
    public static decimal ParseAmount(string s)
    {
        string cleaned = s.Replace("$", "").Replace(",", "").Trim();
        return decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal v)
            ? v : throw new FormatException("Please enter a number such as 45.50.");
    }

    /// <summary>Strict yyyy-MM-dd parsing, so ambiguous dates like 03/04/2026 are rejected.</summary>
    public static DateTime ParseDate(string s) =>
        DateTime.TryParseExact(s, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)
            ? d : throw new FormatException($"Please enter a real date in {DateFormat} format (e.g. 2026-11-30).");

    /// <summary>Accepts yyyy-MM, returns the first day of that month.</summary>
    public static DateTime ParseMonth(string s) =>
        DateTime.TryParseExact(s, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)
            ? d : throw new FormatException("Please enter a month in yyyy-MM format (e.g. 2026-11).");

    /// <summary>
    /// Accepts "Income"/"Expense", "I"/"E". Rejects numbers such as "1"
    /// (Enum.TryParse would otherwise accept them — see defect D-03).
    /// </summary>
    public static TransactionType ParseType(string s)
    {
        string v = s.Trim().ToLowerInvariant();
        return v switch
        {
            "income" or "i" => TransactionType.Income,
            "expense" or "e" => TransactionType.Expense,
            _ => throw new FormatException("Type must be Income or Expense (I/E).")
        };
    }

    public static bool Confirm(string question)
    {
        while (true)
        {
            Console.Write($"{question} (y/n): ");
            string answer = (ReadLine() ?? "").ToLowerInvariant();
            if (answer is "y" or "yes") return true;
            if (answer is "n" or "no" or "") return false;
            ConsoleUI.WriteError("Please answer y or n.");
        }
    }
}
