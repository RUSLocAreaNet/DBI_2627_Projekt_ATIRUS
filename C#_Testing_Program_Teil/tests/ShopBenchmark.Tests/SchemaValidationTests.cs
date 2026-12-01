using MongoDB.Bson;
using MongoDB.Driver;
using ShopBenchmark.Core.Config;
using ShopBenchmark.Core.Mongo;
using Xunit;
using Xunit.Abstractions;

namespace ShopBenchmark.Tests;

/// <summary>Creates two scratch collections: one with the $jsonSchema validator, one without.</summary>
public sealed class SchemaCollections : IAsyncLifetime
{
    public const string WithSchema = "schema_tests_validated";
    public const string WithoutSchema = "schema_tests_plain";

    public IMongoDatabase Db { get; }

    public SchemaCollections()
    {
        var settings = BenchmarkSettings.Load();
        Db = new MongoClient(settings.MongoConnectionString).GetDatabase(settings.MongoDatabase);
    }

    public IMongoCollection<BsonDocument> Validated => Db.GetCollection<BsonDocument>(WithSchema);
    public IMongoCollection<BsonDocument> Plain => Db.GetCollection<BsonDocument>(WithoutSchema);

    public async Task InitializeAsync()
    {
        await Db.DropCollectionAsync(WithSchema);
        await Db.DropCollectionAsync(WithoutSchema);
        await OrderSchema.CreateCollectionAsync(Db, WithSchema);
        await Db.CreateCollectionAsync(WithoutSchema);
    }

    public async Task DisposeAsync()
    {
        await Db.DropCollectionAsync(WithSchema);
        await Db.DropCollectionAsync(WithoutSchema);
    }
}

/// <summary>
/// Bonus task "JSON schema": documents that violate order.schema.json must be rejected
/// (MongoDB error 121 = DocumentValidationFailure). The same documents are accepted without the schema.
/// </summary>
public class SchemaValidationTests : IClassFixture<SchemaCollections>
{
    private const int DocumentValidationFailure = 121;

    private readonly SchemaCollections _db;
    private readonly ITestOutputHelper _output;

    public SchemaValidationTests(SchemaCollections db, ITestOutputHelper output)
    {
        _db = db;
        _output = output;
    }

    /// <summary>A document that matches the schema. Each test breaks exactly one rule.</summary>
    private static BsonDocument ValidOrder() => new()
    {
        { "orderDate", new DateTime(2024, 5, 1, 12, 0, 0, DateTimeKind.Utc) },
        { "customer", new BsonDocument
            {
                { "customerId", 1 },
                { "firstName", "Anna" },
                { "lastName", "Huber" },
                { "email", "anna.huber1@example.com" }
            }
        },
        { "items", new BsonArray
            {
                new BsonDocument
                {
                    { "itemId", 1 },
                    { "name", "Tastatur Pro 123" },
                    { "description", "Kabellos Tastatur in Schwarz" },
                    { "price", new Decimal128(49.90m) }
                }
            }
        }
    };

    private static BsonDocument FirstItem(BsonDocument order) => order["items"].AsBsonArray[0].AsBsonDocument;

    public static IEnumerable<object[]> Violations => new[]
    {
        new object[] { "missing customer" },
        new object[] { "missing orderDate" },
        new object[] { "orderDate as string" },
        new object[] { "invalid email" },
        new object[] { "empty first name" },
        new object[] { "empty items array" },
        new object[] { "negative price" },
        new object[] { "price as double instead of decimal" },
        new object[] { "item without name" },
        new object[] { "unknown top-level field" },
        new object[] { "unknown field in customer" },
        new object[] { "customerId as string" }
    };

    private static BsonDocument Break(string violation)
    {
        var doc = ValidOrder();
        switch (violation)
        {
            case "missing customer": doc.Remove("customer"); break;
            case "missing orderDate": doc.Remove("orderDate"); break;
            case "orderDate as string": doc["orderDate"] = "2024-05-01"; break;
            case "invalid email": doc["customer"]["email"] = "not-an-email"; break;
            case "empty first name": doc["customer"]["firstName"] = ""; break;
            case "empty items array": doc["items"] = new BsonArray(); break;
            case "negative price": FirstItem(doc)["price"] = new Decimal128(-1m); break;
            case "price as double instead of decimal": FirstItem(doc)["price"] = 49.90; break;
            case "item without name": FirstItem(doc).Remove("name"); break;
            case "unknown top-level field": doc["discountCode"] = "XMAS"; break;
            case "unknown field in customer": doc["customer"]["phone"] = "+43 1 234"; break;
            case "customerId as string": doc["customer"]["customerId"] = "1"; break;
            default: throw new ArgumentException(violation);
        }
        return doc;
    }

    [Fact]
    public async Task Valid_document_is_accepted()
    {
        await _db.Validated.InsertOneAsync(ValidOrder());
    }

    [Theory]
    [MemberData(nameof(Violations))]
    public async Task Invalid_document_is_rejected_by_schema(string violation)
    {
        var doc = Break(violation);
        var ex = await Assert.ThrowsAsync<MongoWriteException>(() => _db.Validated.InsertOneAsync(doc));

        Assert.Equal(DocumentValidationFailure, ex.WriteError.Code);
        _output.WriteLine($"Rejected ({violation}): {ex.WriteError.Message}");
        _output.WriteLine(ex.WriteError.Details?.ToJson() ?? "");
    }

    [Theory]
    [MemberData(nameof(Violations))]
    public async Task Same_invalid_document_is_accepted_without_schema(string violation)
    {
        await _db.Plain.InsertOneAsync(Break(violation));
    }

    [Fact]
    public async Task Update_that_breaks_the_schema_is_rejected()
    {
        var doc = ValidOrder();
        await _db.Validated.InsertOneAsync(doc);

        var filter = Builders<BsonDocument>.Filter.Eq("_id", doc["_id"]);
        var update = Builders<BsonDocument>.Update.Set("items.0.price", new Decimal128(-5m));

        var ex = await Assert.ThrowsAsync<MongoWriteException>(() => _db.Validated.UpdateOneAsync(filter, update));
        Assert.Equal(DocumentValidationFailure, ex.WriteError.Code);
    }

    [Fact]
    public async Task Bulk_insert_with_one_invalid_document_keeps_the_valid_ones()
    {
        var before = await _db.Validated.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty);
        var docs = new[] { ValidOrder(), Break("negative price"), ValidOrder() };

        var ex = await Assert.ThrowsAsync<MongoBulkWriteException<BsonDocument>>(() =>
            _db.Validated.InsertManyAsync(docs, new InsertManyOptions { IsOrdered = false }));

        Assert.Single(ex.WriteErrors);
        Assert.Equal(DocumentValidationFailure, ex.WriteErrors[0].Code);
        Assert.Equal(before + 2, await _db.Validated.CountDocumentsAsync(FilterDefinition<BsonDocument>.Empty));
    }
}
