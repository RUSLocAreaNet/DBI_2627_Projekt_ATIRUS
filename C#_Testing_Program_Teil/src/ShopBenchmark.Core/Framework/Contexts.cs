using MongoDB.Bson;
using MongoDB.Driver;
using MySqlConnector;
using ShopBenchmark.Core.Config;
using ShopBenchmark.Core.Data;
using ShopBenchmark.Core.Mongo;

namespace ShopBenchmark.Core.Framework;

/// <summary>Everything a test needs to run against MySQL. The connection is already open.</summary>
public sealed class SqlContext
{
    public required MySqlConnection Connection { get; init; }
    public required Dataset Data { get; init; }
    public required BenchmarkSettings Settings { get; init; }

    public MySqlCommand Command(string sql, params (string Name, object? Value)[] parameters)
    {
        var cmd = new MySqlCommand(sql, Connection);
        foreach (var (name, value) in parameters) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }
}

/// <summary>Everything a test needs to run against MongoDB.</summary>
public sealed class MongoContext
{
    public required IMongoDatabase Database { get; init; }
    public required string CollectionName { get; init; }
    public required Dataset Data { get; init; }
    public required BenchmarkSettings Settings { get; init; }

    /// <summary>Typed access (OrderDocument).</summary>
    public IMongoCollection<OrderDocument> Orders => Database.GetCollection<OrderDocument>(CollectionName);

    /// <summary>Untyped access, convenient for aggregation pipelines and raw updates.</summary>
    public IMongoCollection<BsonDocument> RawOrders => Database.GetCollection<BsonDocument>(CollectionName);

    public async Task<List<BsonDocument>> AggregateAsync(params BsonDocument[] stages)
    {
        var pipeline = PipelineDefinition<BsonDocument, BsonDocument>.Create(stages);
        using var cursor = await RawOrders.AggregateAsync(pipeline);
        return await cursor.ToListAsync();
    }
}
