using MongoDB.Bson;
using MongoDB.Driver;
using MySqlConnector;
using ShopBenchmark.Core.Mongo;

namespace ShopBenchmark.Core.Tests.Find;

internal static class MongoFilters
{
    public static FilterDefinition<OrderDocument> Year2024 =>
        Builders<OrderDocument>.Filter.Gte(o => o.OrderDate, TestPeriod.From) &
        Builders<OrderDocument>.Filter.Lt(o => o.OrderDate, TestPeriod.To);
}

internal static class MongoProjection
{
    /// <summary>{ orderDate: 1, "customer.firstName": 1, "customer.lastName": 1, "customer.email": 1 }</summary>
    public static ProjectionDefinition<OrderDocument> Summary => Builders<OrderDocument>.Projection
        .Include(o => o.OrderDate)
        .Include(o => o.Customer.FirstName)
        .Include(o => o.Customer.LastName)
        .Include(o => o.Customer.Email);

    public static OrderSummary ToSummary(BsonDocument d)
    {
        var c = d["customer"].AsBsonDocument;
        return new OrderSummary(d["orderDate"].ToUniversalTime(), c["firstName"].AsString, c["lastName"].AsString, c["email"].AsString);
    }
}

internal static class SqlProjection
{
    public const string Sql = """
        SELECT o.OrderDate, c.FirstName, c.LastName, c.Email
        FROM Orders o
        JOIN Customer c ON c.CustomerId = o.OrderCustomer
        WHERE o.OrderDate >= @from AND o.OrderDate < @to
        """;

    public static async Task<List<OrderSummary>> ReadAsync(MySqlCommand cmd)
    {
        var rows = new List<OrderSummary>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
            rows.Add(new OrderSummary(reader.GetDateTime(0), reader.GetString(1), reader.GetString(2), reader.GetString(3)));
        return rows;
    }
}
