# Shop database – MySQL / InnoDB in Docker

## Start
```bash
docker compose up -d
docker compose ps        # wait until STATUS shows "healthy"
```
On the first start, `init/01-schema.sql` creates the tables in the `shop` database.

## Connect
```bash
docker exec -it shop-innodb mysql -ushop_user -pshop_pass shop
```
Check the tables and engine:
```sql
SHOW TABLES;
SELECT TABLE_NAME, ENGINE FROM information_schema.TABLES WHERE TABLE_SCHEMA = 'shop';
```

C# connection string (MySqlConnector / MySql.Data):
```
Server=localhost;Port=3306;Database=shop;User ID=shop_user;Password=shop_pass;AllowLoadLocalInfile=true;
```

## Schema
```
Customer (CustomerId PK, FirstName, LastName, Email UNIQUE)
   1
   |
   n
Orders   (OrderId PK, OrderDate, OrderCustomer FK -> Customer)
   1
   |
   n
ItemOrder (OrderId FK, ItemId FK)   PK = (OrderId, ItemId)
   n
   |
   1
Item     (ItemId PK, Name, Description, Price)
```

## Reset (wipe all data and re-run the init script)
```bash
docker compose down -v
docker compose up -d
```
