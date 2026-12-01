using ShopBenchmark.Core.Framework;
using ShopBenchmark.Core.Mongo;
using ShopBenchmark.Core.Relational;

namespace ShopBenchmark.Core.Tests.Write;

/// <summary>
/// Writes the whole dataset of the current scale (100 / 1,000 / 100,000 orders).
/// SQL: Customer + Item + Orders + ItemOrder (4 tables, multi-row INSERT, one transaction).
/// Mongo: one embedded document per order (InsertMany).
/// </summary>
public sealed class InsertOrdersTest : BenchmarkTest
{
    public override string Name => "Write_InsertOrders";
    public override string Category => "Write";
    public override int Order => 0;
    public override string Description => "Insert all orders incl. customers and items (batched)";
    public override bool IsReadOnly => false;
    public override bool PopulatesDatabase => true;

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        long rows = await SqlSeeder.InsertAsync(ctx.Connection, ctx.Data, ctx.Settings.BatchSize);
        return new TestResult(ctx.Data.Orders.Count, Note: $"{rows} rows in 4 tables");
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        long docs = await MongoSeeder.InsertAsync(ctx.Orders, ctx.Data, ctx.Settings.BatchSize);
        return new TestResult(docs, Note: $"{docs} documents");
    }
}
