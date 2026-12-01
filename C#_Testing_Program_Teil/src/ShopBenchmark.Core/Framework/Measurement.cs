namespace ShopBenchmark.Core.Framework;

/// <summary>Timing and result of one test on one target at one scale.</summary>
public sealed record Measurement(
    int Scale,
    string TestName,
    string Category,
    string Description,
    bool Comparable,
    string Target,
    IReadOnlyList<double> RunsMs,
    TestResult? Result,
    string? Error)
{
    public bool Success => Error is null;
    public double MedianMs => Median(RunsMs);
    public double MinMs => RunsMs.Count == 0 ? double.NaN : RunsMs.Min();
    public double AvgMs => RunsMs.Count == 0 ? double.NaN : RunsMs.Average();

    private static double Median(IReadOnlyList<double> values)
    {
        if (values.Count == 0) return double.NaN;
        var sorted = values.OrderBy(v => v).ToArray();
        int mid = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
    }
}

public sealed class BenchmarkReport
{
    public List<string> Targets { get; } = new();
    public List<Measurement> Measurements { get; } = new();

    /// <summary>Orders left in each target after all tests of a scale (should be equal).</summary>
    public Dictionary<(int Scale, string Target), long> FinalOrderCounts { get; } = new();

    public DateTime StartedAt { get; } = DateTime.Now;

    public IEnumerable<int> Scales => Measurements.Select(m => m.Scale).Distinct();

    /// <summary>
    /// true  = all targets returned the same count and checksum,
    /// false = they differ or a target failed,
    /// null  = not comparable by design.
    /// </summary>
    public bool? IsConsistent(int scale, string testName)
    {
        var ms = Measurements.Where(m => m.Scale == scale && m.TestName == testName).ToList();
        if (ms.Count == 0) return null;
        if (ms.Any(m => !m.Success)) return false;
        if (!ms[0].Comparable) return null;
        return ms.Select(m => m.Result!.Count).Distinct().Count() == 1
            && ms.Select(m => m.Result!.Checksum).Distinct().Count() == 1;
    }

    public bool AllSucceeded => Measurements.All(m => m.Success);
}
