using System.Text;
using ShopBenchmark.Core.Config;
using ShopBenchmark.Core.Framework;

// Usage:
//   dotnet run --project src/ShopBenchmark.Console                      all tests, all scales from benchmarksettings.json
//   dotnet run --project src/ShopBenchmark.Console -- --list            show available tests
//   dotnet run --project src/ShopBenchmark.Console -- --scales 100,1000 --tests "Write*,Find*" --targets MySql,Mongo --repeat 5

Console.OutputEncoding = Encoding.UTF8;

var settings = BenchmarkSettings.Load(GetArg("--settings"));
if (GetArg("--scales") is { } scales) settings.Scales = scales.Split(',').Select(int.Parse).ToList();
if (GetArg("--targets") is { } targets) settings.Targets = Split(targets);
if (GetArg("--tests") is { } tests) settings.Tests = Split(tests);
if (GetArg("--repeat") is { } repeat) settings.Repetitions = int.Parse(repeat);

var selected = TestRegistry.Select(settings.Tests);

if (args.Contains("--list"))
{
    Console.WriteLine($"{"Order",5}  {"Category",-12} {"Test",-30} Description");
    foreach (var t in TestRegistry.All)
        Console.WriteLine($"{t.Order,5}  {t.Category,-12} {t.Name,-30} {t.Description}");
    return 0;
}

if (selected.Count == 0)
{
    Console.Error.WriteLine($"No test matches: {string.Join(", ", settings.Tests)}. Use --list.");
    return 1;
}

Console.WriteLine($"Targets: {string.Join(", ", settings.Targets)}");
Console.WriteLine($"Scales:  {string.Join(", ", settings.Scales)}");
Console.WriteLine($"Tests:   {string.Join(", ", selected.Select(t => t.Name))}");
Console.WriteLine();

try
{
    var runner = new BenchmarkRunner(settings, Console.WriteLine);
    var report = await runner.RunAsync(selected);

    Console.WriteLine(ResultWriter.ToConsoleTable(report));
    var (md, csv) = ResultWriter.Save(report, settings.ResultsDirectory);
    Console.WriteLine($"Saved: {Path.GetFullPath(md)}");
    Console.WriteLine($"       {Path.GetFullPath(csv)}");
    return report.AllSucceeded ? 0 : 2;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Benchmark aborted: {ex.Message}");
    Console.Error.WriteLine("Are both containers running? (docker compose ps in InnoDB_Container_Teil and Mongo_Container_Teil)");
    return 1;
}

string? GetArg(string name)
{
    int i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static List<string> Split(string s) => s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
