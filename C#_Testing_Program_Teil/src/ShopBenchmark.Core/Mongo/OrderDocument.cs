using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using ShopBenchmark.Core.Data;

namespace ShopBenchmark.Core.Mongo;

// Embedded model ("optimised for frontend"), identical to Mongo_Container_Teil/README.md:
// { _id, orderDate, customer: { customerId, firstName, lastName, email }, items: [ { itemId, name, description, price } ] }

public sealed class OrderDocument
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("orderDate")]
    public DateTime OrderDate { get; set; }

    [BsonElement("customer")]
    public CustomerEmbedded Customer { get; set; } = null!;

    [BsonElement("items")]
    public List<ItemEmbedded> Items { get; set; } = new();

    public static OrderDocument FromOrder(Order o) => new()
    {
        OrderDate = o.OrderDate,
        Customer = new CustomerEmbedded
        {
            CustomerId = o.Customer.CustomerId,
            FirstName = o.Customer.FirstName,
            LastName = o.Customer.LastName,
            Email = o.Customer.Email
        },
        Items = o.Items.Select(i => new ItemEmbedded
        {
            ItemId = i.ItemId,
            Name = i.Name,
            Description = i.Description,
            Price = i.Price
        }).ToList()
    };
}

public sealed class CustomerEmbedded
{
    [BsonElement("customerId")] public int CustomerId { get; set; }
    [BsonElement("firstName")] public string FirstName { get; set; } = "";
    [BsonElement("lastName")] public string LastName { get; set; } = "";
    [BsonElement("email")] public string Email { get; set; } = "";
}

public sealed class ItemEmbedded
{
    [BsonElement("itemId")] public int ItemId { get; set; }
    [BsonElement("name")] public string Name { get; set; } = "";
    [BsonElement("description")] public string? Description { get; set; }

    // Decimal128 = exact like DECIMAL(10,2) in MySQL (the driver's default for decimal would be a string)
    [BsonElement("price"), BsonRepresentation(BsonType.Decimal128)]
    public decimal Price { get; set; }
}
