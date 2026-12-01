using ShopBenchmark.Core.Config;
using ShopBenchmark.Core.Framework;
using Xunit;
using Xunit.Abstractions;

namespace ShopBenchmark.Tests;

/// <summary>
/// One xUnit test case per BenchmarkTest (found automatically, so new tests appear here without changes).
/// Each case starts from fresh data (UnitTestScale orders), runs the test on every target,
/// checks that all databases returned the same result and writes the times to the test output.
/// </summary>
public class BenchmarkTestCases
{
    private readonly ITestOutputHelper _output;
    public BenchmarkTestCases(ITestOutputHelper output) => _output = output;

    public static IEnumerable<object[]> AllTests => TestRegistry.All.Select(t => new object[] { t.Name });

    [Theory]
    [MemberData(nameof(AllTests))]
    public async Task Test_runs_on_all_databases_with_same_result(string testName)
    {
        var settings = BenchmarkSettings.Load();
        var test = TestRegistry.Get(testName);
        var runner = new BenchmarkRunner(settings, _output.WriteLine);

        var measurements = await runner.RunSingleAsync(test, settings.UnitTestScale);

        _output.WriteLine("");
        _output.WriteLine($"{test.Name} ({test.Description}) – {settings.UnitTestScale:N0} orders");
        foreach (var m in measurements)
            _output.WriteLine(m.Success
                ? $"  {m.Target,-12} median {m.MedianMs,10:N2} ms  min {m.MinMs,10:N2} ms  count {m.Result!.Count,8}  {m.Result.Checksum}"
                : $"  {m.Target,-12} ERROR {m.Error}");

        Assert.All(measurements, m => Assert.True(m.Success, $"{m.Target}: {m.Error}"));
        Assert.All(measurements, m => Assert.True(m.Result!.Count > 0, $"{m.Target} returned nothing"));

        if (test.ResultsComparable)
        {
            var reference = measurements[0];
            foreach (var m in measurements.Skip(1))
            {
                Assert.Equal(reference.Result!.Count, m.Result!.Count);
                Assert.Equal(reference.Result.Checksum, m.Result.Checksum);
            }
        }
    }
}
