using MongoDB.Driver;
using ShopBenchmark.Core.Framework;
using ShopBenchmark.Core.Mongo;

namespace ShopBenchmark.Core.Tests.Delete;

/// <summary>
/// Delete with filter: all orders before 2024.
/// SQL also removes the matching ItemOrder rows (ON DELETE CASCADE); in Mongo the items are part of the document.
/// </summary>
public sealed class DeleteOrdersBefore2024Test : BenchmarkTest
{
    public override string Name => "Delete1_OrdersBefore2024";
    public override string Category => "Delete";
    public override int Order => 400;
    public override string Description => "Delete all orders before 2024 (SQL: cascades to ItemOrder)";
    public override bool IsReadOnly => false;

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command("DELETE FROM Orders WHERE OrderDate < @before", ("@before", TestPeriod.From));
        return new TestResult(await cmd.ExecuteNonQueryAsync());
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var result = await ctx.Orders.DeleteManyAsync(Builders<OrderDocument>.Filter.Lt(o => o.OrderDate, TestPeriod.From));
        return new TestResult(result.DeletedCount);
    }
}
