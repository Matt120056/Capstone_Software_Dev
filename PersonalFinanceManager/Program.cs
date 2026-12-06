using System.Globalization;
using PersonalFinanceManager.Data;
using PersonalFinanceManager.Services;
using PersonalFinanceManager.UI;

namespace PersonalFinanceManager;

/// <summary>
/// Entry point: wires up persistence, business logic and the console UI.
///
/// Optional arguments:
///   --data &lt;path&gt;   use a different JSON data file (handy for demos/testing)
///   --reset         ignore the saved file and start from the synthetic sample data
/// </summary>
class Program
{
    static int Main(string[] args)
    {
        // Show amounts as $1,234.56 regardless of the PC's regional settings.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-CA");
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-CA");

        string? dataPath = null;
        bool reset = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--data" && i + 1 < args.Length) dataPath = args[++i];
            else if (args[i] == "--reset") reset = true;
        }

        var storage = new JsonStorage(dataPath);
        var manager = new FinanceManager();
        string exportFolder = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(storage.FilePath))!, "..", "exports");
        var ui = new ConsoleUI(manager, storage, Path.GetFullPath(exportFolder));

        Console.WriteLine("Personal Finance Manager - all records are synthetic sample data.");

        LoadResult result = reset
            ? new LoadResult { Status = LoadStatus.Missing, Message = "--reset requested." }
            : storage.Load();

        if (result.Status == LoadStatus.Loaded)
        {
            int skipped = manager.LoadData(result.Transactions, result.Budgets);
            ConsoleUI.WriteSuccess($"{result.Message} ({manager.Transactions.Count} transactions, {manager.Budgets.Count} budgets)");
            if (skipped > 0)
                ConsoleUI.WriteWarning($"Warning: {skipped} invalid or duplicate record(s) in the file were skipped.");
        }
        else
        {
            // Missing / empty / corrupt / unreadable: never crash, start from sample data.
            if (result.Status == LoadStatus.Missing) Console.WriteLine(result.Message);
            else ConsoleUI.WriteWarning("Warning: " + result.Message);

            manager.LoadData(SeedData.GetTransactions(), SeedData.GetBudgets());
            ui.UnsavedChanges = true;
            Console.WriteLine($"Starting with {manager.Transactions.Count} synthetic sample transactions and {manager.Budgets.Count} budgets.");
        }

        try
        {
            ui.Run();
        }
        catch (EndOfInputException)
        {
            Console.WriteLine("\nInput ended. Exiting without saving.");
        }
        return 0;
    }
}
