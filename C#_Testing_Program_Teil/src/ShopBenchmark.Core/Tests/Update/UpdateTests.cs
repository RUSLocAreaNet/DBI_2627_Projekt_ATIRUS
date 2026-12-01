using MongoDB.Bson;
using MongoDB.Driver;
using ShopBenchmark.Core.Framework;

namespace ShopBenchmark.Core.Tests.Update;

/// <summary>
/// Update with filter: every item that costs more than 900 gets 10.00 more expensive.
/// SQL changes a handful of rows in Item. Mongo has to change every embedded copy of those items
/// in every order (arrayFilters) – that's the price of embedding, so the counts differ by design.
/// </summary>
public sealed class UpdateItemPriceFilteredTest : BenchmarkTest
{
    public override string Name => "Update1_ItemPriceFiltered";
    public override string Category => "Update";
    public override int Order => 300;
    public override string Description => "Price + 10 for items with price > 900 (SQL: Item rows, Mongo: embedded copies)";
    public override bool IsReadOnly => false;
    public override bool ResultsComparable => false;

    private const decimal Threshold = 900m;
    private const decimal Increase = 10m;

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command("UPDATE Item SET Price = Price + @inc WHERE Price > @threshold",
            ("@inc", Increase), ("@threshold", Threshold));
        int rows = await cmd.ExecuteNonQueryAsync();
        return new TestResult(rows, Note: "Item rows");
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var filter = new BsonDocument("items.price", new BsonDocument("$gt", new Decimal128(Threshold)));
        var update = new BsonDocument("$inc", new BsonDocument("items.$[i].price", new Decimal128(Increase)));
        var options = new UpdateOptions
        {
            ArrayFilters = new[]
            {
                new BsonDocumentArrayFilterDefinition<BsonDocument>(
                    new BsonDocument("i.price", new BsonDocument("$gt", new Decimal128(Threshold))))
            }
        };
        var result = await ctx.RawOrders.UpdateManyAsync(filter, update, options);
        return new TestResult(result.ModifiedCount, Note: "order documents");
    }
}

/// <summary>Update without filter: every order date moves one day later.</summary>
public sealed class UpdateAllOrderDatesTest : BenchmarkTest
{
    public override string Name => "Update2_AllOrderDates";
    public override string Category => "Update";
    public override int Order => 310;
    public override string Description => "Order date + 1 day for ALL orders (no filter)";
    public override bool IsReadOnly => false;

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command("UPDATE Orders SET OrderDate = DATE_ADD(OrderDate, INTERVAL 1 DAY)");
        return new TestResult(await cmd.ExecuteNonQueryAsync());
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        // Update with aggregation pipeline: { $set: { orderDate: { $dateAdd: { startDate: "$orderDate", unit: "day", amount: 1 } } } }
        var stage = new BsonDocument("$set", new BsonDocument("orderDate",
            new BsonDocument("$dateAdd", new BsonDocument { { "startDate", "$orderDate" }, { "unit", "day" }, { "amount", 1 } })));
        var update = Builders<BsonDocument>.Update.Pipeline(PipelineDefinition<BsonDocument, BsonDocument>.Create(new[] { stage }));

        var result = await ctx.RawOrders.UpdateManyAsync(FilterDefinition<BsonDocument>.Empty, update);
        return new TestResult(result.ModifiedCount);
    }
}
