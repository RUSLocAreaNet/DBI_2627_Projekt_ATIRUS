# ShopBenchmark – MySQL (InnoDB) vs. MongoDB

C# program that writes the same data into both databases and measures CRUD operations.

| Project | Purpose |
|---|---|
| `src/ShopBenchmark.Core` | Data generator, seeders, all benchmark tests, runner, result tables |
| `src/ShopBenchmark.Console` | Command-line runner → console table + `results/*.md` / `*.csv` |
| `tests/ShopBenchmark.Tests` | xUnit: one test case per benchmark test, full suite per scale, JSON-schema violation tests |

## Requirements
- .NET 8 SDK
- Both containers running and healthy:
  ```bash
  cd ../InnoDB_Container_Teil && docker compose up -d
  cd ../Mongo_Container_Teil  && docker compose up -d
  ```
  The program wipes and refills `shop` (MySQL) and the collections `orders` / `orders_schema` (Mongo) on every run.

## Run
```bash
dotnet run --project src/ShopBenchmark.Console                    # everything from benchmarksettings.json
dotnet run --project src/ShopBenchmark.Console -- --list          # list all tests
dotnet run --project src/ShopBenchmark.Console -- --scales 100,1000 --tests "Write*,Find*" --targets MySql,Mongo --repeat 5
```
Use `-c Release` for the numbers you hand in.

Unit tests (the "Tracking von Unittests" variant):
```bash
dotnet test --filter "Category!=FullBenchmark"                    # per-test cases + schema tests (fast)
dotnet test --filter "Category=FullBenchmark" --logger "console;verbosity=detailed"   # full suite 100 / 1,000 / 100,000
```
Times are written to the test output (Visual Studio Test Explorer → "Open additional output").

## What is measured
Per scale (100 / 1,000 / 100,000 orders): generate data → empty all databases → run tests in this order on one dataset:

| Order | Test | SQL | Mongo |
|---|---|---|---|
| 0 | `Write_InsertOrders` | Customer + Item + Orders + ItemOrder, multi-row INSERT, 1 transaction | InsertMany of embedded documents |
| 100 | `Find1_All` | 4-table JOIN, mapped to objects | `find({})` |
| 110 | `Find2_Filter` | + `WHERE` orders of 2024 | `find({orderDate: {$gte, $lt}})` |
| 120 | `Find3_FilterProjection` | only date, customer name, email (2-table JOIN) | + projection |
| 130 | `Find4_FilterProjectionSort` | + `ORDER BY OrderDate DESC` | + `sort({orderDate: -1})` |
| 200 | `Agg1_TopCustomersRevenue2024` | `GROUP BY` customer, `SUM(Price)` | `$match` → `$group` → `$sort` → `$limit` |
| 210 | `Agg2_RevenuePerMonth2024` | `GROUP BY DATE_FORMAT(...)` | `$group` by `$dateToString` |
| 220 | `Agg3_TopSellingItems` | `GROUP BY` item over ItemOrder | `$unwind` items → `$group` |
| 300 | `Update1_ItemPriceFiltered` | `UPDATE Item ... WHERE Price > 900` | `updateMany` with `arrayFilters` on every embedded copy |
| 310 | `Update2_AllOrderDates` | `UPDATE Orders` without `WHERE` | `updateMany({}, [{$set: {$dateAdd}}])` |
| 400 | `Delete1_OrdersBefore2024` | `DELETE ... WHERE` (+ cascade to ItemOrder) | `deleteMany` with filter |

- Read-only tests: 1 warm-up run + 3 measured runs (median reported). Writes/updates/deletes run once.
- Connection opening and data generation are not timed.
- **Check column**: every test returns a count and a checksum (e.g. sum of all prices returned). `OK` means
  all databases returned exactly the same data. `n/a` = different by design (Update1: SQL changes ~20 Item rows,
  Mongo changes thousands of documents – that's the cost of embedding).

### Targets
| Target | What it is |
|---|---|
| `MySql` | InnoDB container, tables from `01-schema.sql` |
| `Mongo` | embedded model, collection `orders`, no validation |
| `MongoSchema` | same model, collection `orders_schema` with `$jsonSchema` validator (`Mongo/order.schema.json`) |

Comparing `Mongo` with `MongoSchema` shows the runtime cost of schema validation (mostly on writes/updates).

## Bonus parts
- **Aggregation (0.5)**: `Tests/Aggregation/AggregationTests.cs`: three aggregation queries, each compared with the same query in SQL.
- **JSON schema (0.75)**: `Mongo/order.schema.json` + the `MongoSchema` target for the runtime comparison +
  `tests/ShopBenchmark.Tests/SchemaValidationTests.cs`: 12 documents that each break one rule (missing customer, bad email,
  negative price, price as double, unknown field, …) must be rejected with error 121. The same documents are accepted
  by a collection without schema. There are also tests for an invalid update and a bulk insert with one bad document.

## Adding a new test
Create a class anywhere in `ShopBenchmark.Core` (e.g. `Tests/Find/MyNewTest.cs`):

```csharp
public sealed class FindByEmailTest : BenchmarkTest
{
    public override string Name => "Find5_ByEmail";
    public override string Category => "Find";
    public override int Order => 140;                 // runs after Find4, before the aggregations
    public override string Description => "Orders of one customer by email";

    public override async Task<TestResult> RunSqlAsync(SqlContext ctx)
    {
        await using var cmd = ctx.Command(SqlOrderReader.SelectFullOrders + " WHERE c.Email = @e", ("@e", "anna.huber1@example.com"));
        return Checks.Orders(await SqlOrderReader.ReadAsync(cmd));
    }

    public override async Task<TestResult> RunMongoAsync(MongoContext ctx)
    {
        var docs = await ctx.Orders.Find(o => o.Customer.Email == "anna.huber1@example.com").ToListAsync();
        return Checks.Documents(docs);
    }
}
```
That's all. It's picked up automatically by the console runner, `--list`, and as a new xUnit test case.
For a mutating test also set `IsReadOnly => false`. If SQL and Mongo legitimately return different counts, set `ResultsComparable => false`.

**New database variant** (e.g. Mongo with an index for the index bonus): add a case in `TargetFactory`
(`Framework/Targets.cs`) and add the name to `Targets` in `benchmarksettings.json`. All tests then run against it too.

## Troubleshooting
- `Unable to connect` → containers not running or not healthy yet (`docker compose ps`).
- Tables missing in MySQL → see `InnoDB_Container_Teil/README.md` (reset with `docker compose down -v`).
- The `#` in the folder name `C#_Testing_Program_Teil` can confuse some .NET tools. If `dotnet build` fails with
  strange path errors, copy this folder to a path without `#` (or rename it) and try again.
