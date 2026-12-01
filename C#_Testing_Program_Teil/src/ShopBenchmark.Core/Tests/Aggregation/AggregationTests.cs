using MongoDB.Bson;
using ShopBenchmark.Core.Framework;

namespace ShopBenchmark.Core.Tests.Aggregation;

// Bonus task: queries that need an aggregation (GROUP BY vs. aggregation pipeline).
// The Mongo pipelines are written as BsonDocuments so they read like in mongosh.

/// <summary>Top 10 customers by revenue in 2024 (filter + group + sort + limit).</summary>
public sealed class TopCustomersByRevenueTest : BenchmarkTest
{
    public override string Name => "Agg1_TopCustomersRevenue2024";
    public override string Category => "Aggregation";
    public override int Order => 200;
    public override string Description => "Top 10 customers by revenue in 2024 ($match, $group, $sort, $limit)";

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command("""
            SELECT c.CustomerId, COUNT(DISTINCT o.OrderId) AS OrderCount, SUM(i.Price) AS Revenue
            FROM Orders o
            JOIN Customer  c  ON c.CustomerId = o.OrderCustomer
            JOIN ItemOrder io ON io.OrderId   = o.OrderId
            JOIN Item      i  ON i.ItemId     = io.ItemId
            WHERE o.OrderDate >= @from AND o.OrderDate < @to
            GROUP BY c.CustomerId
            ORDER BY Revenue DESC, c.CustomerId
            LIMIT 10
            """, ("@from", TestPeriod.From), ("@to", TestPeriod.To));

        var rows = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            rows.Add($"{reader.GetInt32(0)}:{reader.GetInt64(1)}:{Checks.Money(reader.GetDecimal(2))}");
        return new TestResult(rows.Count, string.Join(",", rows));
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var result = await ctx.AggregateAsync(
            new BsonDocument("$match", new BsonDocument("orderDate",
                new BsonDocument { { "$gte", TestPeriod.From }, { "$lt", TestPeriod.To } })),
            new BsonDocument("$group", new BsonDocument
            {
                { "_id", "$customer.customerId" },
                { "orderCount", new BsonDocument("$sum", 1) },
                { "revenue", new BsonDocument("$sum", new BsonDocument("$sum", "$items.price")) }  // sum per order, then per customer
            }),
            new BsonDocument("$sort", new BsonDocument { { "revenue", -1 }, { "_id", 1 } }),
            new BsonDocument("$limit", 10));

        var rows = result.Select(d => $"{d["_id"].ToInt32()}:{d["orderCount"].ToInt64()}:{Checks.Money(Checks.Dec(d["revenue"]))}").ToList();
        return new TestResult(rows.Count, string.Join(",", rows));
    }
}

/// <summary>Number of orders and revenue per month in 2024.</summary>
public sealed class RevenuePerMonthTest : BenchmarkTest
{
    public override string Name => "Agg2_RevenuePerMonth2024";
    public override string Category => "Aggregation";
    public override int Order => 210;
    public override string Description => "Orders and revenue per month in 2024 (group by date expression)";

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command("""
            SELECT DATE_FORMAT(o.OrderDate, '%Y-%m') AS Month,
                   COUNT(DISTINCT o.OrderId) AS OrderCount,
                   SUM(i.Price) AS Revenue
            FROM Orders o
            JOIN ItemOrder io ON io.OrderId = o.OrderId
            JOIN Item      i  ON i.ItemId   = io.ItemId
            WHERE o.OrderDate >= @from AND o.OrderDate < @to
            GROUP BY Month
            ORDER BY Month
            """, ("@from", TestPeriod.From), ("@to", TestPeriod.To));

        var rows = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            rows.Add($"{reader.GetString(0)}:{reader.GetInt64(1)}:{Checks.Money(reader.GetDecimal(2))}");
        return new TestResult(rows.Count, string.Join(",", rows));
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var result = await ctx.AggregateAsync(
            new BsonDocument("$match", new BsonDocument("orderDate",
                new BsonDocument { { "$gte", TestPeriod.From }, { "$lt", TestPeriod.To } })),
            new BsonDocument("$group", new BsonDocument
            {
                { "_id", new BsonDocument("$dateToString", new BsonDocument { { "format", "%Y-%m" }, { "date", "$orderDate" } }) },
                { "orderCount", new BsonDocument("$sum", 1) },
                { "revenue", new BsonDocument("$sum", new BsonDocument("$sum", "$items.price")) }
            }),
            new BsonDocument("$sort", new BsonDocument("_id", 1)));

        var rows = result.Select(d => $"{d["_id"].AsString}:{d["orderCount"].ToInt64()}:{Checks.Money(Checks.Dec(d["revenue"]))}").ToList();
        return new TestResult(rows.Count, string.Join(",", rows));
    }
}

/// <summary>Top 10 best-selling items over all orders (Mongo needs $unwind on the embedded array).</summary>
public sealed class TopItemsTest : BenchmarkTest
{
    public override string Name => "Agg3_TopSellingItems";
    public override string Category => "Aggregation";
    public override int Order => 220;
    public override string Description => "Top 10 items by times sold, all orders ($unwind + $group)";

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command("""
            SELECT i.ItemId, COUNT(*) AS Sold, SUM(i.Price) AS Revenue
            FROM ItemOrder io
            JOIN Item i ON i.ItemId = io.ItemId
            GROUP BY i.ItemId
            ORDER BY Sold DESC, i.ItemId
            LIMIT 10
            """);

        var rows = new List<string>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            rows.Add($"{reader.GetInt32(0)}:{reader.GetInt64(1)}:{Checks.Money(reader.GetDecimal(2))}");
        return new TestResult(rows.Count, string.Join(",", rows));
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var result = await ctx.AggregateAsync(
            new BsonDocument("$unwind", "$items"),
            new BsonDocument("$group", new BsonDocument
            {
                { "_id", "$items.itemId" },
                { "sold", new BsonDocument("$sum", 1) },
                { "revenue", new BsonDocument("$sum", "$items.price") }
            }),
            new BsonDocument("$sort", new BsonDocument { { "sold", -1 }, { "_id", 1 } }),
            new BsonDocument("$limit", 10));

        var rows = result.Select(d => $"{d["_id"].ToInt32()}:{d["sold"].ToInt64()}:{Checks.Money(Checks.Dec(d["revenue"]))}").ToList();
        return new TestResult(rows.Count, string.Join(",", rows));
    }
}
