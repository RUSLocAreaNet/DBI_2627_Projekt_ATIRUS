namespace ShopBenchmark.Core.Framework;

/// <summary>
/// Base class for every benchmark test.
///
/// To add a new test: create a class anywhere in ShopBenchmark.Core that derives from BenchmarkTest
/// and has a parameterless constructor. It is found automatically (TestRegistry) – no registration needed.
/// Implement the same operation once for SQL and once for Mongo and return a TestResult, so the runner
/// can time both and check that they produced the same result.
/// </summary>
public abstract class BenchmarkTest
{
    /// <summary>Unique name, used in the result table and for filtering (--tests).</summary>
    public abstract string Name { get; }

    /// <summary>Write, Find, Aggregation, Update, Delete – or anything new.</summary>
    public abstract string Category { get; }

    /// <summary>Execution order within one scale (lower runs first). Mutating tests should come last.</summary>
    public abstract int Order { get; }

    /// <summary>One-line explanation shown in the results.</summary>
    public virtual string Description => "";

    /// <summary>Read-only tests are repeated (warm-up + repetitions). Mutating tests run exactly once.</summary>
    public virtual bool IsReadOnly => true;

    /// <summary>True for the test that fills the database. If no such test is selected, the runner seeds itself.</summary>
    public virtual bool PopulatesDatabase => false;

    /// <summary>
    /// False if SQL and Mongo legitimately return different counts
    /// (e.g. an item price update changes 20 Item rows but thousands of embedded copies).
    /// </summary>
    public virtual bool ResultsComparable => true;

    public abstract Task<TestResult> RunSqlAsync(SqlContext ctx);
    public abstract Task<TestResult> RunMongoAsync(MongoContext ctx);

    public override string ToString() => Name;
}

/// <summary>
/// Count = rows/documents returned or affected.
/// Checksum = optional fingerprint of the content (e.g. sum of prices) to prove both databases returned the same data.
/// </summary>
public sealed record TestResult(long Count, string? Checksum = null, string? Note = null);
