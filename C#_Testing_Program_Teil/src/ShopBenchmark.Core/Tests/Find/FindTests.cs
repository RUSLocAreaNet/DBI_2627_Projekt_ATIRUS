using MongoDB.Driver;
using ShopBenchmark.Core.Framework;
using ShopBenchmark.Core.Mongo;
using ShopBenchmark.Core.Relational;

namespace ShopBenchmark.Core.Tests.Find;

// The four finds required by the task. Each step adds one feature:
// no filter → filter → filter + projection → filter + projection + sort.
// SQL always returns the same shape as Mongo (full orders incl. customer and items, or the same projected fields).

/// <summary>1. Find without filter: all orders with customer and items.</summary>
public sealed class FindAllTest : BenchmarkTest
{
    public override string Name => "Find1_All";
    public override string Category => "Find";
    public override int Order => 100;
    public override string Description => "All orders with customer and items (SQL: 4-table JOIN)";

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command(SqlOrderReader.SelectFullOrders);
        return Checks.Orders(await SqlOrderReader.ReadAsync(cmd));
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var docs = await ctx.Orders.Find(FilterDefinition<OrderDocument>.Empty).ToListAsync();
        return Checks.Documents(docs);
    }
}

/// <summary>2. Find with filter: all orders of 2024.</summary>
public sealed class FindWithFilterTest : BenchmarkTest
{
    public override string Name => "Find2_Filter";
    public override string Category => "Find";
    public override int Order => 110;
    public override string Description => "Orders of 2024 with customer and items";

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command(
            SqlOrderReader.SelectFullOrders + " WHERE o.OrderDate >= @from AND o.OrderDate < @to",
            ("@from", TestPeriod.From), ("@to", TestPeriod.To));
        return Checks.Orders(await SqlOrderReader.ReadAsync(cmd));
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var docs = await ctx.Orders.Find(MongoFilters.Year2024).ToListAsync();
        return Checks.Documents(docs);
    }
}

/// <summary>3. Find with filter and projection: only date and customer name/email.</summary>
public sealed class FindWithFilterProjectionTest : BenchmarkTest
{
    public override string Name => "Find3_FilterProjection";
    public override string Category => "Find";
    public override int Order => 120;
    public override string Description => "Orders of 2024, only date + customer name and email";

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command(SqlProjection.Sql, ("@from", TestPeriod.From), ("@to", TestPeriod.To));
        var rows = await SqlProjection.ReadAsync(cmd);
        return new TestResult(rows.Count, $"customers={rows.Select(r => r.Email).Distinct().Count()}");
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var rows = (await ctx.Orders.Find(MongoFilters.Year2024).Project(MongoProjection.Summary).ToListAsync())
            .Select(MongoProjection.ToSummary).ToList();
        return new TestResult(rows.Count, $"customers={rows.Select(r => r.Email).Distinct().Count()}");
    }
}

/// <summary>4. Find with filter, projection and sort: like 3, newest first.</summary>
public sealed class FindWithFilterProjectionSortTest : BenchmarkTest
{
    public override string Name => "Find4_FilterProjectionSort";
    public override string Category => "Find";
    public override int Order => 130;
    public override string Description => "Like Find3, sorted by order date descending";

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command(SqlProjection.Sql + " ORDER BY o.OrderDate DESC",
            ("@from", TestPeriod.From), ("@to", TestPeriod.To));
        return Result(await SqlProjection.ReadAsync(cmd));
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var rows = (await ctx.Orders.Find(MongoFilters.Year2024)
                .Project(MongoProjection.Summary)
                .Sort(Builders<OrderDocument>.Sort.Descending(o => o.OrderDate))
                .ToListAsync())
            .Select(MongoProjection.ToSummary).ToList();
        return Result(rows);
    }

    // First and last date prove that both databases sorted the same way
    private static TestResult Result(List<OrderSummary> rows) => new(
        rows.Count,
        rows.Count == 0 ? "empty" : $"first={Checks.Date(rows[0].OrderDate)};last={Checks.Date(rows[^1].OrderDate)}");
}
