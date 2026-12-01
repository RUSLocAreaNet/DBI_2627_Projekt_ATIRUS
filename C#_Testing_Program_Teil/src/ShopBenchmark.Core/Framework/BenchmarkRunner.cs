using System.Diagnostics;
using ShopBenchmark.Core.Config;
using ShopBenchmark.Core.Data;

namespace ShopBenchmark.Core.Framework;

/// <summary>
/// Runs tests against all configured targets.
/// Per scale: generate data → reset every target → (seed) → run tests in Order → count remaining orders.
/// </summary>
public sealed class BenchmarkRunner
{
    private readonly BenchmarkSettings _settings;
    private readonly Action<string> _log;

    public BenchmarkRunner(BenchmarkSettings settings, Action<string>? log = null)
    {
        _settings = settings;
        _log = log ?? (_ => { });
    }

    public async Task<BenchmarkReport> RunAsync(IReadOnlyList<BenchmarkTest> tests, IEnumerable<int>? scales = null)
    {
        var report = new BenchmarkReport();
        var ordered = tests.OrderBy(t => t.Order).ThenBy(t => t.Name).ToList();
        var targets = await CreateTargetsAsync();
        report.Targets.AddRange(targets.Select(t => t.Name));

        try
        {
            foreach (int scale in scales ?? _settings.Scales)
            {
                _log($"=== Scale {scale:N0} orders ===");
                var data = DataGenerator.Generate(scale, _settings.RandomSeed);
                _log($"Generated {data.Customers.Count:N0} customers, {data.Items.Count} items, " +
                     $"{data.Orders.Count:N0} orders, {data.ItemOrderCount:N0} order lines");

                await PrepareAsync(targets, data, seed: !ordered.Any(t => t.PopulatesDatabase));

                foreach (var test in ordered)
                    foreach (var target in targets)
                        report.Measurements.Add(await MeasureAsync(target, test, data));

                foreach (var target in targets)
                    report.FinalOrderCounts[(scale, target.Name)] = await target.CountOrdersAsync();
            }
        }
        finally
        {
            foreach (var target in targets) await target.DisposeAsync();
        }
        return report;
    }

    /// <summary>Runs one test on fresh data (used by the xUnit test cases).</summary>
    public async Task<IReadOnlyList<Measurement>> RunSingleAsync(BenchmarkTest test, int scale)
    {
        var targets = await CreateTargetsAsync();
        try
        {
            var data = DataGenerator.Generate(scale, _settings.RandomSeed);
            await PrepareAsync(targets, data, seed: !test.PopulatesDatabase);
            var result = new List<Measurement>();
            foreach (var target in targets) result.Add(await MeasureAsync(target, test, data));
            return result;
        }
        finally
        {
            foreach (var target in targets) await target.DisposeAsync();
        }
    }

    private async Task<List<IBenchmarkTarget>> CreateTargetsAsync()
    {
        var targets = new List<IBenchmarkTarget>();
        foreach (var name in _settings.Targets)
        {
            var target = TargetFactory.Create(name, _settings);
            await target.InitializeAsync();
            targets.Add(target);
        }
        return targets;
    }

    private async Task PrepareAsync(List<IBenchmarkTarget> targets, Dataset data, bool seed)
    {
        foreach (var target in targets)
        {
            await target.ResetAsync();
            if (seed)
            {
                _log($"  seeding {target.Name} (not timed) ...");
                await target.SeedAsync(data);
            }
        }
    }

    private async Task<Measurement> MeasureAsync(IBenchmarkTarget target, BenchmarkTest test, Dataset data)
    {
        var runs = new List<double>();
        TestResult? result = null;
        string? error = null;

        try
        {
            int warmups = test.IsReadOnly ? _settings.WarmupRuns : 0;
            int repetitions = test.IsReadOnly ? Math.Max(1, _settings.Repetitions) : 1;

            for (int i = 0; i < warmups; i++) await target.RunAsync(test, data);

            for (int i = 0; i < repetitions; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                var sw = Stopwatch.StartNew();
                result = await target.RunAsync(test, data);
                sw.Stop();
                runs.Add(sw.Elapsed.TotalMilliseconds);
            }
        }
        catch (Exception ex)
        {
            error = $"{ex.GetType().Name}: {ex.Message}";
        }

        var m = new Measurement(data.Scale, test.Name, test.Category, test.Description, test.ResultsComparable,
                                target.Name, runs, result, error);
        _log(m.Success
            ? $"  {test.Name,-28} {target.Name,-12} {m.MedianMs,10:N1} ms   count={result!.Count:N0}"
            : $"  {test.Name,-28} {target.Name,-12} FAILED: {error}");
        return m;
    }
}
