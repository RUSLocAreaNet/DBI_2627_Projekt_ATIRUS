using System.Text.Json;

namespace ShopBenchmark.Core.Config;

/// <summary>Settings from benchmarksettings.json (all values have defaults).</summary>
public sealed class BenchmarkSettings
{
    public const string FileName = "benchmarksettings.json";

    public string MySqlConnectionString { get; set; } =
        "Server=localhost;Port=3306;Database=shop;User ID=shop_user;Password=shop_pass;DefaultCommandTimeout=600;";

    public string MongoConnectionString { get; set; } = "mongodb://localhost:27017";
    public string MongoDatabase { get; set; } = "shop";

    /// <summary>Number of orders written per run (one full test run per scale).</summary>
    public List<int> Scales { get; set; } = new() { 100, 1000, 100_000 };

    /// <summary>Which databases to compare. Known: MySql, Mongo, MongoSchema.</summary>
    public List<string> Targets { get; set; } = new() { "MySql", "Mongo", "MongoSchema" };

    /// <summary>Test names or categories, wildcards allowed (e.g. "Find*", "Aggregation").</summary>
    public List<string> Tests { get; set; } = new() { "*" };

    /// <summary>Measured runs for read-only tests (writes/updates/deletes always run once).</summary>
    public int Repetitions { get; set; } = 3;

    /// <summary>Unmeasured runs before the measured ones (read-only tests only).</summary>
    public int WarmupRuns { get; set; } = 1;

    /// <summary>Rows per INSERT statement / documents per InsertMany call.</summary>
    public int BatchSize { get; set; } = 1000;

    public int RandomSeed { get; set; } = 42;

    /// <summary>Scale used by the xUnit per-test cases.</summary>
    public int UnitTestScale { get; set; } = 1000;

    public string ResultsDirectory { get; set; } = "results";

    public static BenchmarkSettings Load(string? path = null)
    {
        path ??= Path.Combine(AppContext.BaseDirectory, FileName);
        var settings = File.Exists(path)
            ? JsonSerializer.Deserialize<BenchmarkSettings>(File.ReadAllText(path), new JsonSerializerOptions
              {
                  PropertyNameCaseInsensitive = true,
                  ReadCommentHandling = JsonCommentHandling.Skip,
                  AllowTrailingCommas = true
              }) ?? new BenchmarkSettings()
            : new BenchmarkSettings();

        // Environment variables win (handy for CI or a cloud database)
        settings.MySqlConnectionString = Environment.GetEnvironmentVariable("SHOPBENCH_MYSQL") ?? settings.MySqlConnectionString;
        settings.MongoConnectionString = Environment.GetEnvironmentVariable("SHOPBENCH_MONGO") ?? settings.MongoConnectionString;
        return settings;
    }
}
