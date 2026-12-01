using MongoDB.Driver;
using ShopBenchmark.Core.Data;

namespace ShopBenchmark.Core.Mongo;

public static class MongoSeeder
{
    /// <summary>Inserts all orders as embedded documents with InsertMany (batchSize documents per call).</summary>
    public static async Task<long> InsertAsync(IMongoCollection<OrderDocument> collection, Dataset data, int batchSize)
    {
        var options = new InsertManyOptions { IsOrdered = false };
        long written = 0;
        for (int offset = 0; offset < data.Orders.Count; offset += batchSize)
        {
            var batch = data.Orders
                .Skip(offset).Take(batchSize)
                .Select(OrderDocument.FromOrder)
                .ToList();
            await collection.InsertManyAsync(batch, options);
            written += batch.Count;
        }
        return written;
    }
}
