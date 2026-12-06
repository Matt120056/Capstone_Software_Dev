using System.Globalization;
using PersonalFinanceManager.Tests;

// Usage:
//   dotnet run --project PersonalFinanceManager.Tests                 -> run and print results
//   dotnet run --project PersonalFinanceManager.Tests -- --md out.md  -> also write a Markdown test matrix

CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-CA");

var outcomes = TestRunner.RunAll(FinanceTests.All());
TestRunner.PrintConsole(outcomes);

int mdIndex = Array.IndexOf(args, "--md");
if (mdIndex >= 0 && mdIndex + 1 < args.Length)
{
    File.WriteAllText(args[mdIndex + 1], TestRunner.ToMarkdown(outcomes));
    Console.WriteLine($"Markdown results written to {args[mdIndex + 1]}");
}

return outcomes.All(o => o.Passed) ? 0 : 1;
