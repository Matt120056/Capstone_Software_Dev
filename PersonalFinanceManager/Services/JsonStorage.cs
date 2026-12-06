using System.Text.Json;
using System.Text.Json.Serialization;
using PersonalFinanceManager.Models;

namespace PersonalFinanceManager.Services;

public enum LoadStatus
{
    Loaded,   // file read and parsed
    Missing,  // file does not exist (first run)
    Empty,    // file exists but is blank
    Corrupt,  // file is not valid JSON for our format (a backup copy is made)
    Error     // file could not be read (permissions, locked, etc.)
}

public class LoadResult
{
    public LoadStatus Status { get; init; }
    public List<Transaction> Transactions { get; init; } = new();
    public List<Budget> Budgets { get; init; } = new();
    public string Message { get; init; } = "";
    public string? BackupPath { get; init; }
}

/// <summary>
/// Persistence layer: saves/loads transactions and budgets as JSON with System.Text.Json.
/// Never throws for missing/empty/corrupt files — it reports a status instead.
/// </summary>
public class JsonStorage
{
    /// <summary>Shape of the JSON file on disk.</summary>
    public class FinanceData
    {
        public int Version { get; set; } = 1;
        public List<Transaction> Transactions { get; set; } = new();
        public List<Budget> Budgets { get; set; } = new();
    }

    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public string FilePath { get; }

    /// <param name="filePath">
    /// Where to store data. Defaults to Data/finance-data.json next to the executable,
    /// so it works the same from Visual Studio (bin\Debug\net8.0) and from `dotnet run`.
    /// </param>
    public JsonStorage(string? filePath = null)
    {
        FilePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "Data", "finance-data.json");
    }

    public static string Serialize(IEnumerable<Transaction> transactions, IEnumerable<Budget> budgets) =>
        JsonSerializer.Serialize(new FinanceData
        {
            Transactions = transactions.ToList(),
            Budgets = budgets.ToList()
        }, Options);

    /// <summary>
    /// Writes to a temporary file first and then replaces the real file, so a crash
    /// mid-save cannot leave a half-written (corrupt) data file.
    /// </summary>
    public bool Save(IEnumerable<Transaction> transactions, IEnumerable<Budget> budgets, out string message)
    {
        string tempPath = FilePath + ".tmp";
        try
        {
            string? dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            File.WriteAllText(tempPath, Serialize(transactions, budgets));
            File.Move(tempPath, FilePath, overwrite: true);

            message = $"Data saved to {FilePath}";
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            TryDelete(tempPath);
            message = $"Unable to save data: {ex.Message}";
            return false;
        }
    }

    public LoadResult Load()
    {
        if (!File.Exists(FilePath))
            return new LoadResult { Status = LoadStatus.Missing, Message = $"No data file found at {FilePath}." };

        string json;
        try
        {
            json = File.ReadAllText(FilePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new LoadResult { Status = LoadStatus.Error, Message = $"Unable to read data file: {ex.Message}" };
        }

        if (string.IsNullOrWhiteSpace(json))
            return new LoadResult { Status = LoadStatus.Empty, Message = "Data file is empty." };

        try
        {
            var data = JsonSerializer.Deserialize<FinanceData>(json, Options)
                       ?? throw new JsonException("File contains no data object.");

            return new LoadResult
            {
                Status = LoadStatus.Loaded,
                Transactions = data.Transactions ?? new List<Transaction>(),
                Budgets = data.Budgets ?? new List<Budget>(),
                Message = $"Loaded data from {FilePath}."
            };
        }
        catch (JsonException ex)
        {
            string? backup = BackupCorruptFile();
            return new LoadResult
            {
                Status = LoadStatus.Corrupt,
                BackupPath = backup,
                Message = $"Data file is malformed ({ex.Message.Split('.')[0]})." +
                          (backup != null ? $" A copy was kept at {backup}." : "")
            };
        }
    }

    /// <summary>Keeps a copy of a corrupt file so the next save does not destroy it.</summary>
    private string? BackupCorruptFile()
    {
        try
        {
            string backup = Path.ChangeExtension(FilePath, null) + $".corrupt-{DateTime.Now:yyyyMMdd-HHmmss}.json";
            File.Copy(FilePath, backup, overwrite: true);
            return backup;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static void TryDelete(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { }
    }
}
