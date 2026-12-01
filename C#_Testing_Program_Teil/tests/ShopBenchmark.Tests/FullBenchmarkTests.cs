using ShopBenchmark.Core.Config;
using ShopBenchmark.Core.Framework;
using Xunit;
using Xunit.Abstractions;

namespace ShopBenchmark.Tests;

/// <summary>
/// Runs the complete suite (write → finds → aggregations → updates → delete) on one dataset per scale,
/// like the console app, and saves the result tables (results/*.md, *.csv next to the test binaries).
/// 100,000 orders take a few minutes. Skip with: dotnet test --filter "Category!=FullBenchmark"
/// </summary>
[Trait("Category", "FullBenchmark")]
public class FullBenchmarkTests
{
    private readonly ITestOutputHelper _output;
    public FullBenchmarkTests(ITestOutputHelper output) => _output = output;

    [Theory]
    [InlineData(100)]
    [InlineData(1000)]
    [InlineData(100_000)]
    public async Task Full_suite(int scale)
    {
        var settings = BenchmarkSettings.Load();
        var runner = new BenchmarkRunner(settings, _output.WriteLine);

        var report = await runner.RunAsync(TestRegistry.Select(settings.Tests), new[] { scale });

        _output.WriteLine(ResultWriter.ToConsoleTable(report));
        var (md, _) = ResultWriter.Save(report, settings.ResultsDirectory);
        _output.WriteLine($"Saved {Path.GetFullPath(md)}");

        Assert.True(report.AllSucceeded, "Some tests failed – see output.");
        foreach (var testName in report.Measurements.Select(m => m.TestName).Distinct())
            Assert.NotEqual(false, report.IsConsistent(scale, testName));

        var finalCounts = report.FinalOrderCounts.Where(kv => kv.Key.Scale == scale).Select(kv => kv.Value).Distinct();
        Assert.Single(finalCounts);
    }
}
