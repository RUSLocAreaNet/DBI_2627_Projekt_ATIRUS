using System.Globalization;
using MongoDB.Bson;
using ShopBenchmark.Core.Data;
using ShopBenchmark.Core.Framework;
using ShopBenchmark.Core.Mongo;

namespace ShopBenchmark.Core.Tests;

/// <summary>Shared filter values, so SQL and Mongo always use exactly the same parameters.</summary>
public static class TestPeriod
{
    /// <summary>Filter used by the find/aggregation tests: all orders of 2024.</summary>
    public static readonly DateTime From = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public static readonly DateTime To = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
}

/// <summary>Builds TestResults with a checksum so the runner can prove both databases returned the same data.</summary>
public static class Checks
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static TestResult Orders(IReadOnlyCollection<Order> orders) => new(
        orders.Count,
        $"lines={orders.Sum(o => o.Items.Count)};sum={orders.Sum(o => o.Items.Sum(i => i.Price)).ToString("F2", Inv)}");

    public static TestResult Documents(IReadOnlyCollection<OrderDocument> docs) => new(
        docs.Count,
        $"lines={docs.Sum(d => d.Items.Count)};sum={docs.Sum(d => d.Items.Sum(i => i.Price)).ToString("F2", Inv)}");

    public static string Date(DateTime d) => d.ToString("yyyy-MM-dd HH:mm:ss", Inv);
    public static string Money(decimal d) => d.ToString("F2", Inv);

    /// <summary>Reads a number from an aggregation result (Decimal128, double, int or long).</summary>
    public static decimal Dec(BsonValue v) => v.BsonType switch
    {
        BsonType.Decimal128 => (decimal)v.AsDecimal128,
        BsonType.Double => (decimal)v.AsDouble,
        BsonType.Int32 => v.AsInt32,
        BsonType.Int64 => v.AsInt64,
        _ => throw new InvalidCastException($"Not a number: {v.BsonType}")
    };
}

/// <summary>Result row of the projection tests (identical shape for SQL and Mongo).</summary>
public sealed record OrderSummary(DateTime OrderDate, string FirstName, string LastName, string Email);
