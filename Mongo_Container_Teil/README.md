# Shop database – MongoDB in Docker (embedded model)

## Start
```bash
docker compose up -d
docker compose ps        # wait until STATUS shows "healthy"
docker logs shop-mongo   # shows "Fertig: 1000 Dokumente ..." and one example document
```
On the first start, `init/01-seed.js` creates the collection `orders` in the `shop` database and
fills it with `SEED_ORDERS` orders (default 1000, see `docker-compose.yml`).

## Connect
```bash
docker exec -it shop-mongo mongosh shop
```
```js
db.orders.countDocuments()
db.orders.findOne()
```

C# connection string (MongoDB.Driver):
```
mongodb://localhost:27017
```
Database: `shop`, Collection: `orders`. MongoDB Compass works with the same connection string.

## Schema (embedded, "optimised for frontend")
One collection `orders`. Customer and items are embedded in each order document,
so one order can be read with a single query (no JOIN / `$lookup`).

```json
{
  "_id": ObjectId("..."),
  "orderDate": ISODate("2023-09-19T03:52:49Z"),
  "customer": {
    "customerId": 7,
    "firstName": "Ali",
    "lastName": "Leitner",
    "email": "ali.leitner7@example.com"
  },
  "items": [
    { "itemId": 165, "name": "Kugelschreiber Max 540", "description": "Premium Kugelschreiber in Weiß", "price": NumberDecimal("490.34") },
    { "itemId": 125, "name": "Laptopständer Air 974", "description": "...", "price": NumberDecimal("...") }
  ]
}
```

| Relational (InnoDB_Container_Teil) | MongoDB |
|---|---|
| `Orders` row | document in `orders` |
| `Customer` (FK `OrderCustomer`) | embedded object `customer` |
| `Item` + junction table `ItemOrder` (m:n) | embedded array `items` |
| `CustomerId`, `ItemId` | kept as `customer.customerId`, `items[].itemId` |
| `DECIMAL(10,2)` | `Decimal128` |

## Test data (seed)
| | |
|---|---|
| Orders | `SEED_ORDERS` (default 1000) |
| Customers | max(10, orders / 10), unique emails |
| Items | 200 |
| Items per order | 1 – 5 (distinct) |
| Order date | 2023-01-01 – 2025-12-31 (second precision) |
| Price | 1.00 – 1000.00 |

Fixed random seed: the same number of orders always produces the same data.
The seed script is only meant to check the container and the structure. For the benchmark,
the C# test program should write the data so both databases get exactly the same data.

## Change the number of orders (scaling)
Re-seed while the container is running (e.g. 100,000 orders):
```bash
docker exec -e SEED_ORDERS=100000 shop-mongo mongosh /docker-entrypoint-initdb.d/01-seed.js
```

## Reset (wipe all data and re-run the init script)
```bash
docker compose down -v
docker compose up -d
```
