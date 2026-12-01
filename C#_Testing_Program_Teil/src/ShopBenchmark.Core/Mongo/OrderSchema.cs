using System.Reflection;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ShopBenchmark.Core.Mongo;

/// <summary>The $jsonSchema validator (Mongo/order.schema.json, embedded in the assembly).</summary>
public static class OrderSchema
{
    public static BsonDocument Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("order.schema.json")
            ?? throw new InvalidOperationException("Embedded resource order.schema.json not found.");
        using var reader = new StreamReader(stream);
        return BsonDocument.Parse(reader.ReadToEnd());
    }

    /// <summary>Creates a collection that rejects every insert/update that violates the schema.</summary>
    public static async Task CreateCollectionAsync(IMongoDatabase db, string collectionName)
    {
        var command = new BsonDocument
        {
            { "create", collectionName },
            { "validator", new BsonDocument("$jsonSchema", Load()) },
            { "validationLevel", "strict" },
            { "validationAction", "error" }
        };
        await db.RunCommandAsync<BsonDocument>(command);
    }
}
