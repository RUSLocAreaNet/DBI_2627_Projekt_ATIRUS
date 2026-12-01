namespace ShopBenchmark.Core.Data;

// Domain model shared by both databases.
// The generator creates it once; the relational and the Mongo seeder write exactly the same data.

public sealed record Customer(int CustomerId, string FirstName, string LastName, string Email);

public sealed record Item(int ItemId, string Name, string? Description, decimal Price);

public sealed class Order
{
    public int OrderId { get; init; }
    public DateTime OrderDate { get; init; }
    public required Customer Customer { get; init; }
    public List<Item> Items { get; init; } = new();
}

/// <summary>All data for one benchmark scale.</summary>
public sealed class Dataset
{
    public required int Scale { get; init; }
    public required IReadOnlyList<Customer> Customers { get; init; }
    public required IReadOnlyList<Item> Items { get; init; }
    public required IReadOnlyList<Order> Orders { get; init; }

    public int ItemOrderCount => Orders.Sum(o => o.Items.Count);
}
