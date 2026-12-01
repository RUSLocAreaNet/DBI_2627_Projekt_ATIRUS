using MongoDB.Bson;
using MongoDB.Driver;
using MySqlConnector;
using ShopBenchmark.Core.Config;
using ShopBenchmark.Core.Data;
using ShopBenchmark.Core.Mongo;
using ShopBenchmark.Core.Relational;

namespace ShopBenchmark.Core.Framework;

/// <summary>One database variant that tests run against (e.g. MySQL, Mongo, Mongo with JSON schema).</summary>
public interface IBenchmarkTarget : IAsyncDisposable
{
    string Name { get; }
    Task InitializeAsync();
    /// <summary>Removes all data (and recreates collections / validators).</summary>
    Task ResetAsync();
    Task SeedAsync(Dataset data);
    Task<TestResult> RunAsync(BenchmarkTest test, Dataset data);
    Task<long> CountOrdersAsync();
}

public sealed class MySqlTarget : IBenchmarkTarget
{
    private readonly BenchmarkSettings _settings;
    private MySqlConnection? _conn;

    public MySqlTarget(BenchmarkSettings settings) => _settings = settings;

    public string Name => "MySql";

    private MySqlConnection Conn => _conn ?? throw new InvalidOperationException("Call InitializeAsync first.");

    public async Task InitializeAsync()
    {
        _conn = new MySqlConnection(_settings.MySqlConnectionString);
        await _conn.OpenAsync();
    }

    public async Task ResetAsync()
    {
        await using var cmd = new MySqlCommand("""
            SET FOREIGN_KEY_CHECKS = 0;
            TRUNCATE TABLE ItemOrder;
            TRUNCATE TABLE Orders;
            TRUNCATE TABLE Customer;
            TRUNCATE TABLE Item;
            SET FOREIGN_KEY_CHECKS = 1;
            """, Conn);
        await cmd.ExecuteNonQueryAsync();
    }

    public Task SeedAsync(Dataset data) => SqlSeeder.InsertAsync(Conn, data, _settings.BatchSize);

    public Task<TestResult> RunAsync(BenchmarkTest test, Dataset data) =>
        test.RunSqlAsync(new SqlContext { Connection = Conn, Data = data, Settings = _settings });

    public async Task<long> CountOrdersAsync()
    {
        await using var cmd = new MySqlCommand("SELECT COUNT(*) FROM Orders", Conn);
        return Convert.ToInt64(await cmd.ExecuteScalarAsync());
    }

    public async ValueTask DisposeAsync()
    {
        if (_conn is not null) await _conn.DisposeAsync();
    }
}

public sealed class MongoTarget : IBenchmarkTarget
{
    private readonly BenchmarkSettings _settings;
    private readonly string _collection;
    private readonly bool _useSchema;
    private IMongoDatabase? _db;

    public MongoTarget(string name, BenchmarkSettings settings, string collection, bool useSchema)
    {
        Name = name;
        _settings = settings;
        _collection = collection;
        _useSchema = useSchema;
    }

    public string Name { get; }

    private IMongoDatabase Db => _db ?? throw new InvalidOperationException("Call InitializeAsync first.");

    public async Task InitializeAsync()
    {
        _db = new MongoClient(_settings.MongoConnectionString).GetDatabase(_settings.MongoDatabase);
        await _db.RunCommandAsync<BsonDocument>(new BsonDocument("ping", 1));   // fail early if not reachable
    }

    public async Task ResetAsync()
    {
        await Db.DropCollectionAsync(_collection);
        if (_useSchema) await OrderSchema.CreateCollectionAsync(Db, _collection);
        else await Db.CreateCollectionAsync(_collection);
    }

    public Task SeedAsync(Dataset data) =>
        MongoSeeder.InsertAsync(Db.GetCollection<OrderDocument>(_collection), data, _settings.BatchSize);

    public Task<TestResult> RunAsync(BenchmarkTest test, Dataset data) =>
        test.RunMongoAsync(new MongoContext { Database = Db, CollectionName = _collection, Data = data, Settings = _settings });

    public Task<long> CountOrdersAsync() =>
        Db.GetCollection<BsonDocument>(_collection).CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}

public static class TargetFactory
{
    /// <summary>Known targets. Add a new variant here (e.g. "MongoIndexed") and list it in benchmarksettings.json.</summary>
    public static IBenchmarkTarget Create(string name, BenchmarkSettings settings) => name.ToLowerInvariant() switch
    {
        "mysql" => new MySqlTarget(settings),
        "mongo" => new MongoTarget("Mongo", settings, "orders", useSchema: false),
        "mongoschema" => new MongoTarget("MongoSchema", settings, "orders_schema", useSchema: true),
        _ => throw new ArgumentException($"Unknown target '{name}'. Known: MySql, Mongo, MongoSchema.")
    };
}
