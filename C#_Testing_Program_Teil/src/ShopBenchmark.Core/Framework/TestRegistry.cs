using System.Reflection;
using System.Text.RegularExpressions;

namespace ShopBenchmark.Core.Framework;

/// <summary>Finds all BenchmarkTest classes via reflection.</summary>
public static class TestRegistry
{
    private static readonly Lazy<IReadOnlyList<BenchmarkTest>> AllTests = new(() => Discover(typeof(TestRegistry).Assembly));

    /// <summary>All tests in ShopBenchmark.Core, sorted by Order.</summary>
    public static IReadOnlyList<BenchmarkTest> All => AllTests.Value;

    public static IReadOnlyList<BenchmarkTest> Discover(params Assembly[] assemblies) => assemblies
        .SelectMany(a => a.GetTypes())
        .Where(t => typeof(BenchmarkTest).IsAssignableFrom(t) && !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) is not null)
        .Select(t => (BenchmarkTest)Activator.CreateInstance(t)!)
        .OrderBy(t => t.Order).ThenBy(t => t.Name)
        .ToList();

    public static BenchmarkTest Get(string name) =>
        All.FirstOrDefault(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
        ?? throw new ArgumentException($"No test named '{name}'.");

    /// <summary>Selects tests whose name or category matches one of the patterns (* and ? wildcards).</summary>
    public static IReadOnlyList<BenchmarkTest> Select(IEnumerable<string> patterns)
    {
        var regexes = patterns
            .Select(p => new Regex("^" + Regex.Escape(p.Trim()).Replace(@"\*", ".*").Replace(@"\?", ".") + "$",
                                   RegexOptions.IgnoreCase))
            .ToList();
        return All.Where(t => regexes.Any(r => r.IsMatch(t.Name) || r.IsMatch(t.Category))).ToList();
    }
}
