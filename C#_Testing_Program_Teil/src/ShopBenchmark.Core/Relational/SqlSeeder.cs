using System.Text;
using MySqlConnector;
using ShopBenchmark.Core.Data;

namespace ShopBenchmark.Core.Relational;

public static class SqlSeeder
{
    /// <summary>
    /// Writes Customer, Item, Orders and ItemOrder with multi-row INSERTs (batchSize rows per statement)
    /// in one transaction. Returns the total number of rows written.
    /// </summary>
    public static async Task<long> InsertAsync(MySqlConnection conn, Dataset data, int batchSize)
    {
        await using var tx = await conn.BeginTransactionAsync();
        long rows = 0;

        rows += await InsertBatchedAsync(conn, tx, "Customer",
            new[] { "CustomerId", "FirstName", "LastName", "Email" },
            data.Customers, c => new object?[] { c.CustomerId, c.FirstName, c.LastName, c.Email }, batchSize);

        rows += await InsertBatchedAsync(conn, tx, "Item",
            new[] { "ItemId", "Name", "Description", "Price" },
            data.Items, i => new object?[] { i.ItemId, i.Name, i.Description, i.Price }, batchSize);

        rows += await InsertBatchedAsync(conn, tx, "Orders",
            new[] { "OrderId", "OrderDate", "OrderCustomer" },
            data.Orders, o => new object?[] { o.OrderId, o.OrderDate, o.Customer.CustomerId }, batchSize);

        var itemOrders = data.Orders.SelectMany(o => o.Items.Select(i => (ItemId: i.ItemId, OrderId: o.OrderId))).ToList();
        rows += await InsertBatchedAsync(conn, tx, "ItemOrder",
            new[] { "ItemId", "OrderId" },
            itemOrders, x => new object?[] { x.ItemId, x.OrderId }, batchSize);

        await tx.CommitAsync();
        return rows;
    }

    private static async Task<long> InsertBatchedAsync<T>(
        MySqlConnection conn, MySqlTransaction tx, string table, string[] columns,
        IReadOnlyList<T> rows, Func<T, object?[]> values, int batchSize)
    {
        long written = 0;
        string header = $"INSERT INTO {table} ({string.Join(", ", columns)}) VALUES ";

        for (int offset = 0; offset < rows.Count; offset += batchSize)
        {
            int count = Math.Min(batchSize, rows.Count - offset);
            await using var cmd = new MySqlCommand { Connection = conn, Transaction = tx };
            var sql = new StringBuilder(header);

            for (int r = 0; r < count; r++)
            {
                var v = values(rows[offset + r]);
                sql.Append(r == 0 ? "(" : ",(");
                for (int c = 0; c < v.Length; c++)
                {
                    string name = $"@p{r}_{c}";
                    if (c > 0) sql.Append(',');
                    sql.Append(name);
                    cmd.Parameters.AddWithValue(name, v[c] ?? DBNull.Value);
                }
                sql.Append(')');
            }

            cmd.CommandText = sql.ToString();
            written += await cmd.ExecuteNonQueryAsync();
        }
        return written;
    }
}
