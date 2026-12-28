# CLAUDE.md: Inventory & Order Management API

## 1. Project overview
A RESTful Web API for managing products, stock, customers, and orders, built in C# with ASP.NET Core.
Goal of the project: demonstrate OOP, clean layered architecture, Entity Framework Core, SQL (including stored procedures), Swagger documentation, and unit testing with xUnit.

Owner context: the developer is a fresh graduate learning the .NET stack. Keep code simple, readable, and well named. Prefer clarity over cleverness, and explain non-obvious choices in short comments. This is a portfolio project, so every feature should be something the developer can explain in an interview.

## 2. Tech stack
- .NET 8 (LTS), ASP.NET Core Web API (controllers, not minimal APIs)
- C# with nullable reference types enabled
- Entity Framework Core 8 (code-first, migrations)
- SQL Server 2022 (Docker) or LocalDB on Windows
- Swagger / OpenAPI via Swashbuckle (with XML comments)
- xUnit + Moq + FluentAssertions for tests; EF Core SQLite in-memory or InMemory provider for service tests
- AutoMapper is NOT used. Write simple manual mapping methods to keep the code explicit.

## 3. Solution structure
```
InventoryOrderApi/
  InventoryOrderApi.sln
  src/
    InventoryOrder.Api/            # controllers, Program.cs, middleware, Swagger config
    InventoryOrder.Core/           # entities, enums, interfaces, DTOs, exceptions
    InventoryOrder.Infrastructure/ # DbContext, migrations, repositories, SQL scripts
  tests/
    InventoryOrder.Tests/          # xUnit tests
  README.md
  CLAUDE.md
```
Layers: Api -> Core <- Infrastructure. Core has no dependency on EF Core or ASP.NET.

## 4. Commands
```
dotnet restore
dotnet build
dotnet run --project src/InventoryOrder.Api
dotnet test
dotnet ef migrations add <Name> --project src/InventoryOrder.Infrastructure --startup-project src/InventoryOrder.Api
dotnet ef database update --project src/InventoryOrder.Infrastructure --startup-project src/InventoryOrder.Api
```
SQL Server in Docker:
```
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=Your_strong_Passw0rd" -p 1433:1433 --name sql -d mcr.microsoft.com/mssql/server:2022-latest
```
Keep the connection string in `appsettings.Development.json` and in user-secrets. Never commit real passwords.

## 5. Domain model
All entities inherit from `BaseEntity` (`Id`, `CreatedAt`, `UpdatedAt`).

| Entity | Fields | Notes |
|---|---|---|
| Category | Name (unique), Description | 1 to many Products |
| Product | Name, Sku (unique), Description, Price (decimal 18,2), StockQuantity, ReorderLevel, CategoryId, IsActive | soft delete via IsActive |
| Customer | FullName, Email (unique), Phone, Address | 1 to many Orders |
| Order | OrderNumber (unique), CustomerId, OrderDate, Status, TotalAmount | 1 to many OrderItems |
| OrderItem | OrderId, ProductId, Quantity, UnitPrice | UnitPrice copied from Product at order time |
| StockMovement | ProductId, Change (+/-), Reason, CreatedAt | audit trail for every stock change |

Enum `OrderStatus`: Pending, Confirmed, Shipped, Delivered, Cancelled.

## 6. OOP requirements (must be visible in the code)
- Inheritance: `BaseEntity`.
- Abstraction and interfaces: `IProductService`, `IOrderService`, `ICustomerService`, `ICategoryService`, repository interfaces (`IRepository<T>` plus specific ones where needed).
- Encapsulation: entity methods such as `Product.DecreaseStock(int qty)` and `Product.IncreaseStock(int qty)` enforce rules (cannot go below zero).
- Polymorphism: a discount strategy, `IDiscountStrategy` with `NoDiscount` and `BulkDiscount` (for example 10% when quantity >= 10), chosen by `OrderService`.
- Dependency injection for all services and repositories (registered in `Program.cs`).
- DTOs for requests and responses. Never return EF entities from controllers.

## 7. API endpoints
Base route: `/api`. Return proper status codes (200, 201, 204, 400, 404, 409).

Categories: `GET /categories`, `GET /categories/{id}`, `POST /categories`, `PUT /categories/{id}`, `DELETE /categories/{id}`
Products: `GET /products` (query: `search`, `categoryId`, `page`, `pageSize`, `lowStockOnly`), `GET /products/{id}`, `POST /products`, `PUT /products/{id}`, `DELETE /products/{id}` (soft delete), `POST /products/{id}/stock` (adjust stock with reason)
Customers: `GET /customers`, `GET /customers/{id}`, `POST /customers`, `PUT /customers/{id}`, `DELETE /customers/{id}`
Orders: `GET /orders` (query: `status`, `customerId`, `from`, `to`, paging), `GET /orders/{id}`, `POST /orders`, `PATCH /orders/{id}/status`, `POST /orders/{id}/cancel`
Reports (use stored procedures):
- `GET /reports/low-stock` calls `sp_GetLowStockProducts`
- `GET /reports/sales?from=&to=` calls `sp_GetSalesSummary`
- `GET /reports/top-products?top=5` calls `sp_GetTopSellingProducts`

## 8. Business rules
1. Creating an order validates that each product exists, is active, and has enough stock. Otherwise return 400 with a clear message.
2. Order creation runs in a single database transaction: create Order and OrderItems, decrease stock, write StockMovement rows, calculate TotalAmount (after discount strategy).
3. Cancelling a Pending or Confirmed order restores stock (and writes StockMovement rows). Shipped or Delivered orders cannot be cancelled (409).
4. Status can only move forward: Pending -> Confirmed -> Shipped -> Delivered. Invalid jumps return 409.
5. SKU, category name, and customer email must be unique (409 on duplicates).
6. A product with existing orders cannot be hard-deleted. Use soft delete.

## 9. Stored procedures
Create them through EF migrations using `migrationBuilder.Sql(...)` (and a matching `Down`), and keep the SQL also in `src/InventoryOrder.Infrastructure/Sql/`.
- `sp_GetLowStockProducts`: products where StockQuantity <= ReorderLevel and IsActive = 1.
- `sp_GetSalesSummary @From, @To`: total orders, total revenue, average order value (exclude Cancelled).
- `sp_GetTopSellingProducts @Top`: product name and total quantity sold, descending.
Call them from repositories with `FromSqlInterpolated` or `Database.SqlQuery`, mapped to DTO result types. Always use parameters (no string concatenation).

## 10. Cross-cutting
- Global exception handling middleware returning `ProblemDetails` (400, 404, 409, 500).
- Input validation with Data Annotations on DTOs (`[Required]`, `[Range]`, `[EmailAddress]`) and `[ApiController]` automatic 400s.
- Async/await everywhere with `CancellationToken` on controller actions.
- Logging with `ILogger` for key business events (order created, stock low).
- Swagger: enable XML comments, add summaries on every action, `[ProducesResponseType]` attributes, and example request bodies where helpful.
- Seed data: 3 categories, 10 products, 3 customers (development only).
- CORS policy ready for a future React client.

## 11. Testing (xUnit)
Aim for 20+ meaningful tests. Minimum coverage:
- `Product.DecreaseStock` and `IncreaseStock` rules.
- `BulkDiscount` and `NoDiscount` calculations.
- `OrderService.CreateOrder`: success path, insufficient stock, inactive product, unknown product, stock decreased correctly, total calculated correctly.
- `OrderService.CancelOrder`: stock restored, invalid status transition rejected.
- `ProductService`: duplicate SKU rejected, soft delete.
- One or two controller tests with mocked services (status codes).
Naming: `MethodName_Scenario_ExpectedResult`. Use Arrange / Act / Assert.

## 12. Coding conventions
- PascalCase for types and methods, camelCase for locals and parameters, `_camelCase` for private fields.
- One class per file, small focused methods, no business logic inside controllers.
- No magic strings: use enums and constants.
- Keep methods under about 30 lines. Extract helpers when needed.
- Commit often with clear messages (`feat: add order creation with stock check`).

## 13. Build order (follow in sequence)
- [ ] Phase 1 (Day 1): Create solution, projects, references, Git repo, `.gitignore`, connect SQL Server, health-check endpoint, Swagger running.
- [ ] Phase 2 (Day 1-2): Entities, `BaseEntity`, DbContext with Fluent API config (keys, unique indexes, decimal precision), first migration, seed data.
- [ ] Phase 3 (Day 2): Category and Product CRUD (service + repository + controller + DTOs), paging and search.
- [ ] Phase 4 (Day 3): Customer CRUD, global exception middleware, validation.
- [ ] Phase 5 (Day 3-4): Orders: create (transaction + stock + discount strategy), get, status changes, cancel.
- [ ] Phase 6 (Day 4-5): Stored procedures via migrations, reports endpoints.
- [ ] Phase 7 (Day 5-6): xUnit tests, fix bugs found by tests.
- [ ] Phase 8 (Day 6): Swagger polish, README with screenshots, push to GitHub.

## 14. Definition of done
- `dotnet build` and `dotnet test` pass with zero failures.
- Every endpoint in section 7 works from Swagger UI.
- Three stored procedures exist and are called by the report endpoints.
- README contains: description, tech stack, setup steps (including Docker SQL command), how to run migrations, how to run tests, endpoint list, and 2 to 3 screenshots of Swagger.
- No secrets in the repository.

## 15. Out of scope (do not add)
Authentication (that lives in the Employee & Task project), payments, file uploads, front end, microservices, caching.
