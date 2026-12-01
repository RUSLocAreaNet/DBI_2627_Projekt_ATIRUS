namespace ShopBenchmark.Core.Data;

/// <summary>
/// Creates reproducible test data (same seed + same scale = same data).
/// Distribution matches Mongo_Container_Teil/init/01-seed.js:
///   customers = max(10, orders / 10), 200 items, 1–5 distinct items per order,
///   order dates 2023-01-01 – 2025-12-31 (second precision), prices 1.00 – 1000.00.
/// </summary>
public static class DataGenerator
{
    public const int ItemCount = 200;

    private static readonly DateTime DateFrom = new(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime DateTo = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly string[] FirstNames =
    {
        "Anna", "Lukas", "Sarah", "David", "Lena", "Jakob", "Laura", "Elias", "Julia", "Maximilian",
        "Sophie", "Felix", "Hannah", "Paul", "Lea", "Tobias", "Marie", "Simon", "Emma", "Florian",
        "Ali", "Ayse", "Mehmet", "Zeynep", "Nikola", "Ivana", "Jan", "Katharina"
    };

    private static readonly string[] LastNames =
    {
        "Huber", "Gruber", "Wagner", "Müller", "Pichler", "Steiner", "Moser", "Mayer", "Hofer", "Leitner",
        "Berger", "Fuchs", "Eder", "Fischer", "Schmid", "Winkler", "Weber", "Schwarz", "Maier", "Schneider",
        "Yilmaz", "Kaya", "Novak", "Horvat", "Rahman", "Hossain", "Bauer", "Wolf", "Lang", "Baumgartner"
    };

    private static readonly string[] Adjectives =
        { "Ergonomisch", "Kabellos", "Kompakt", "Robust", "Premium", "Leicht", "Smart", "Klassisch", "Modern", "Faltbar" };

    private static readonly string[] Products =
    {
        "Tastatur", "Maus", "Monitor", "Headset", "Lautsprecher", "Webcam", "USB-Hub", "Ladekabel",
        "Rucksack", "Schreibtischlampe", "Notizbuch", "Kugelschreiber", "Powerbank", "SSD", "Mikrofon",
        "Bürostuhl", "Laptopständer", "Mauspad", "Router", "Drucker"
    };

    private static readonly string[] Models = { "Pro", "Air", "Max", "Mini", "Plus", "X", "Lite", "Ultra" };

    private static readonly string[] Features =
    {
        "mit langer Akkulaufzeit", "aus recyceltem Material", "mit USB-C Anschluss", "in Schwarz",
        "in Weiß", "mit 2 Jahren Garantie", "für Home-Office", "für Gaming", "besonders leise", "platzsparend"
    };

    public static Dataset Generate(int orderCount, int seed = 42)
    {
        if (orderCount < 1) throw new ArgumentOutOfRangeException(nameof(orderCount));
        var rnd = new Random(seed);
        T Pick<T>(T[] arr) => arr[rnd.Next(arr.Length)];

        int customerCount = Math.Max(10, orderCount / 10);
        var customers = new List<Customer>(customerCount);
        for (int id = 1; id <= customerCount; id++)
        {
            string first = Pick(FirstNames), last = Pick(LastNames);
            customers.Add(new Customer(id, first, last, $"{Ascii(first)}.{Ascii(last)}{id}@example.com"));
        }

        var items = new List<Item>(ItemCount);
        for (int id = 1; id <= ItemCount; id++)
        {
            string adjective = Pick(Adjectives), product = Pick(Products);
            items.Add(new Item(
                id,
                $"{product} {Pick(Models)} {rnd.Next(100, 1000)}",
                $"{adjective} {product} {Pick(Features)}",
                rnd.Next(100, 100_001) / 100m));               // 1.00 – 1000.00
        }

        long totalSeconds = (long)(DateTo - DateFrom).TotalSeconds;
        var orders = new List<Order>(orderCount);
        for (int id = 1; id <= orderCount; id++)
        {
            int itemsInOrder = rnd.Next(1, 6);
            var chosen = new HashSet<int>();
            while (chosen.Count < itemsInOrder) chosen.Add(rnd.Next(ItemCount));

            orders.Add(new Order
            {
                OrderId = id,
                OrderDate = DateFrom.AddSeconds(rnd.NextInt64(totalSeconds)),
                Customer = customers[rnd.Next(customers.Count)],
                Items = chosen.Select(i => items[i]).ToList()
            });
        }

        return new Dataset { Scale = orderCount, Customers = customers, Items = items, Orders = orders };
    }

    private static string Ascii(string s) => s.ToLowerInvariant()
        .Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss");
}
