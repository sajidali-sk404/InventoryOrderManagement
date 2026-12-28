# Inventory & Order Management API

A RESTful Web API for managing products, stock, customers, and orders, built with ASP.NET Core and Entity Framework Core on SQL Server.

The project is a portfolio piece that demonstrates clean layered architecture, object-oriented design, EF Core migrations, stored procedures, input validation, consistent error responses, Swagger documentation, and automated tests.

## Features

- Category, product, customer, and order CRUD through ASP.NET Core controllers.
- Product search, category filtering, low-stock filtering, and paging.
- Explicit stock adjustments with an auditable `StockMovement` history.
- Order creation in a single database transaction: order header, line items, stock decreases, and stock movements.
- Discount strategy polymorphism: 10% off the whole order when total quantity is 10 units or more.
- Forward-only order status transitions (`Pending -> Confirmed -> Shipped -> Delivered`) and cancellation with stock restoration.
- SQL Server report stored procedures for low-stock products, sales summaries, and top-selling products.
- Global ProblemDetails exception handling, Data Annotation validation, logging, CORS for a React client, and Swagger/OpenAPI with XML comments.

## Tech stack

| Area | Choice |
| --- | --- |
| Runtime | .NET 10 (LTS) |
| Web | ASP.NET Core controllers |
| ORM | Entity Framework Core 10 (code-first migrations) |
| Database | SQL Server 2022 (Docker) or LocalDB on Windows |
| API docs | Swashbuckle / Swagger UI |
| Tests | xUnit, Moq, FluentAssertions, EF Core SQLite in-memory |

> `CLAUDE.md` originally specified .NET 8; the solution targets **.NET 10**, as agreed during the build.

## Solution structure

```
InventoryOrderManagement/
  InventoryOrderManagement.sln
  src/
    InventoryOrderManagement.Api/            # Controllers, Program.cs, middleware, Swagger
    InventoryOrderManagement.Core/           # Entities, enums, interfaces, DTOs, services, discounts, exceptions
    InventoryOrderManagement.Infrastructure/ # DbContext, migrations, repositories, SQL scripts
  tests/
    InventoryOrderManagement.Tests/          # xUnit tests
  README.md
  CLAUDE.md
```

Dependencies flow from `Api -> Core <- Infrastructure`. `Core` has no dependency on EF Core or ASP.NET Core.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Either SQL Server 2022 in Docker **or** SQL Server LocalDB on Windows
- `dotnet-ef` tool (only needed for creating or applying migrations manually):
  ```bash
  dotnet tool install --global dotnet-ef --version 10.0.0
  ```

### 1. Start SQL Server in Docker

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=Your_strong_Passw0rd" -p 1433:1433 --name sql -d mcr.microsoft.com/mssql/server:2022-latest
```

Use your own strong password. Do not commit it anywhere in the repository.

### 2. Configure the connection string

The API reads `ConnectionStrings:DefaultConnection` from configuration. In Development it falls back to LocalDB via `appsettings.Development.json`:

```
Server=(localdb)\mssqllocaldb;Database=InventoryOrderDb;Trusted_Connection=True;TrustServerCertificate=True
```

To use the Docker SQL Server instead, store the real connection string in user-secrets (never in `appsettings*.json`):

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=InventoryOrderDb;User Id=sa;Password=Your_strong_Passw0rd;TrustServerCertificate=True" --project src/InventoryOrderManagement.Api
```

### 3. Restore and apply migrations

```bash
dotnet restore
dotnet ef database update --project src/InventoryOrderManagement.Infrastructure --startup-project src/InventoryOrderManagement.Api
```

In the Development environment, the API also calls `Database.MigrateAsync()` and seeds sample data at startup, so running the API once is enough on a fresh database.

### 4. Run the API

```bash
dotnet run --project src/InventoryOrderManagement.Api --launch-profile http
```

- Swagger UI: <http://localhost:5219/swagger>
- Health check: <http://localhost:5219/api/health>

### Seed data (Development only)

When the database has no categories yet, the seeder adds:

- 3 categories: Electronics, Office Supplies, Furniture
- 10 products, including three that start below their reorder level
- 3 customers: Ayesha Khan, Daniel Carter, Sofia Martinez

## Business rules

1. Creating an order validates that every product exists, is active, and has enough stock. Invalid requests return `400` with a clear message.
2. Order creation runs in one transaction: create the order and items, decrease stock, write `StockMovement` rows, and calculate `TotalAmount` after the discount strategy.
3. Cancelling a `Pending` or `Confirmed` order restores stock and writes reversal movements. `Shipped`, `Delivered`, and already-cancelled orders return `409`.
4. Status moves only forward: `Pending -> Confirmed -> Shipped -> Delivered`. Invalid jumps or backward moves return `409`. Use the cancel endpoint to cancel.
5. SKU, category name, and customer email are unique (`409` on duplicates). Emails are stored lowercase and SKUs uppercase.
6. Products are soft-deleted (`IsActive = false`) so historical orders stay intact. Categories with products and customers with orders cannot be deleted (`409`).
7. The bulk discount gives 10% off the whole order subtotal when the total quantity across all lines is 10 or more.

## API endpoints

Base route: `/api`. Errors return `application/problem+json` (`ProblemDetails`) with `400`, `404`, `409`, or `500`.

| Method | Route | Description |
| --- | --- | --- |
| GET | `/health` | Health check |
| GET | `/categories` | List categories |
| GET | `/categories/{id}` | Get one category |
| POST | `/categories` | Create a category |
| PUT | `/categories/{id}` | Update a category |
| DELETE | `/categories/{id}` | Delete a category (`409` if it has products) |
| GET | `/products` | Paged list. Query: `search`, `categoryId`, `page`, `pageSize`, `lowStockOnly` |
| GET | `/products/{id}` | Get one active product |
| POST | `/products` | Create a product and record opening stock |
| PUT | `/products/{id}` | Update product details |
| DELETE | `/products/{id}` | Soft-delete a product |
| POST | `/products/{id}/stock` | Adjust stock up or down with a reason |
| GET | `/customers` | List customers |
| GET | `/customers/{id}` | Get one customer |
| POST | `/customers` | Create a customer |
| PUT | `/customers/{id}` | Update a customer |
| DELETE | `/customers/{id}` | Delete a customer (`409` if they have orders) |
| GET | `/orders` | Paged list. Query: `status`, `customerId`, `from`, `to`, `page`, `pageSize` |
| GET | `/orders/{id}` | Get an order with customer and line items |
| POST | `/orders` | Create an order (transaction, stock check, discount) |
| PATCH | `/orders/{id}/status` | Move the order to its next fulfilment status |
| POST | `/orders/{id}/cancel` | Cancel a `Pending` or `Confirmed` order and restore stock |
| GET | `/reports/low-stock` | Calls `sp_GetLowStockProducts` |
| GET | `/reports/sales?from=&to=` | Calls `sp_GetSalesSummary` (excludes cancelled orders) |
| GET | `/reports/top-products?top=5` | Calls `sp_GetTopSellingProducts` (excludes cancelled orders) |

## Stored procedures

The procedures are defined in SQL scripts and applied through EF migrations (`migrationBuilder.Sql(...)` with a matching `Down`):

- `src/InventoryOrderManagement.Infrastructure/Sql/sp_GetLowStockProducts.sql`
- `src/InventoryOrderManagement.Infrastructure/Sql/sp_GetSalesSummary.sql`
- `src/InventoryOrderManagement.Infrastructure/Sql/sp_GetTopSellingProducts.sql`

Repositories call them with parameterized `Database.SqlQuery<T>` queries.

## Tests

```bash
dotnet test
```

The test suite covers:

- `Product.DecreaseStock` / `IncreaseStock` domain rules
- `BulkDiscount` and `NoDiscount` calculations
- Category, product, customer, and stock services
- Order creation (success, discount, stock decrease, insufficient stock, inactive product, unknown product/customer, duplicate lines, atomicity)
- Order queries, paging, filters, status transitions, and cancellation
- Report service validation and delegation
- Exception handling middleware and controller status codes

## Assumptions and design notes

- `OrderStatus` is stored as text in SQL Server so stored procedures stay readable.
- The bulk discount applies to the entire order subtotal when total quantity is at least 10, not per product line.
- Stock can only change through opening stock, stock adjustments, order creation, and order cancellation; every change writes a `StockMovement`.
- `PUT /api/products/{id}` does not change stock; use the stock endpoint so every change has a reason and audit row.
- Report queries use UTC `datetime2` values and inclusive `from`/`to` bounds.

## Screenshots

Swagger UI running against the seeded database:

![Swagger UI overview](docs/screenshots/swagger-overview.png)

![Orders endpoints in Swagger UI](docs/screenshots/swagger-orders.png)

![Report endpoints in Swagger UI](docs/screenshots/swagger-reports.png)
