using MySqlConnector;
using ShopBenchmark.Core.Data;

namespace ShopBenchmark.Core.Relational;

/// <summary>
/// Reads complete orders (customer + items) via JOIN and maps them into the same object graph
/// that a Mongo document gives – so "find" returns the same thing in both databases.
/// </summary>
public static class SqlOrderReader
{
    public const string SelectFullOrders = """
        SELECT o.OrderId, o.OrderDate,
               c.CustomerId, c.FirstName, c.LastName, c.Email,
               i.ItemId, i.Name, i.Description, i.Price
        FROM Orders o
        JOIN Customer  c  ON c.CustomerId = o.OrderCustomer
        JOIN ItemOrder io ON io.OrderId   = o.OrderId
        JOIN Item      i  ON i.ItemId     = io.ItemId
        """;

    public static async Task<List<Order>> ReadAsync(MySqlCommand cmd)
    {
        var orders = new Dictionary<int, Order>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            int orderId = reader.GetInt32(0);
            if (!orders.TryGetValue(orderId, out var order))
            {
                order = new Order
                {
                    OrderId = orderId,
                    OrderDate = reader.GetDateTime(1),
                    Customer = new Customer(reader.GetInt32(2), reader.GetString(3), reader.GetString(4), reader.GetString(5))
                };
                orders.Add(orderId, order);
            }
            order.Items.Add(new Item(
                reader.GetInt32(6),
                reader.GetString(7),
                reader.IsDBNull(8) ? null : reader.GetString(8),
                reader.GetDecimal(9)));
        }
        return orders.Values.ToList();
    }
}
