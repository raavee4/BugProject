# StockFlow - CRUD and workflow debugging project

A .NET 10 / ASP.NET Core Web API for inventory and order management, now deliberately broken for debugging practice. It contains **24 intentional defects: eight simple, eight medium, and eight complex**. Two are build blockers; 22 are runtime behavior defects. See [QA-FINDINGS.md](QA-FINDINGS.md) for observed symptoms, reproduction steps, expected results and actual results, without source locations or repair instructions.

This is an enterprise-style **learning project**, not a production deployment: authentication, authorization, multi-tenancy, payments, distributed messaging, and a browser UI are intentionally out of scope. Run locally against disposable practice data; do not expose this unauthenticated API to the internet. Some defects leave inconsistent inventory or order records.

The endpoint descriptions and business rules below define the **intended behavior**, not guarantees of this deliberately faulty version. Resolve the build blockers before running or generating migrations. No schema changes were introduced for these exercises; an already-migrated database does not need a new migration for this change.

## Run

Prerequisites: .NET 10 or a compatible newer SDK, SQL Server (LocalDB is configured by default), and EF Core 10 tooling.

```powershell
dotnet restore .\BugProject.csproj
# Only if dotnet-ef is not already installed:
dotnet tool install --global dotnet-ef --version 10.0.16
# If already installed, align the tool version when necessary:
# dotnet tool update --global dotnet-ef --version 10.0.16

# After the build blockers are resolved, select a disposable practice database:
$env:ConnectionStrings__StockFlow = 'Server=(localdb)\MSSQLLocalDB;Database=StockFlowPractice;Trusted_Connection=True;TrustServerCertificate=True'
dotnet ef database update --project .\BugProject.csproj --startup-project .\BugProject.csproj
dotnet run --project .\BugProject.csproj --launch-profile https
```

`InitialCreate` already exists in `Migrations`. Do not generate it again. The app does not apply migrations or seed data automatically. The override above applies to commands in that PowerShell session only. For Visual Studio, set `ConnectionStrings__StockFlow` to the same practice connection in your launch profile before starting the API. Otherwise Visual Studio uses the default database. Start with the requests in `BugProject.http` to populate data.

Default HTTP URL: `http://localhost:5227`; HTTPS: `https://localhost:7120`. Prefer HTTPS (trust the local development certificate with `dotnet dev-certs https --trust` if needed). Swagger UI: `https://localhost:7120/swagger` (or `http://localhost:5227/swagger` with the HTTP profile). Visual Studio opens Swagger automatically on launch. Expand an endpoint and select **Try it out** to send requests. Swagger UI and the OpenAPI JSON at `/openapi/v1.json` are available only in Development. Viewing endpoints does not require a database; database-backed requests require your migrations.

The default connection string uses Windows authentication and database `StockFlow` on `(localdb)\MSSQLLocalDB`. Override `ConnectionStrings:StockFlow` using user secrets or environment variable `ConnectionStrings__StockFlow`; do not commit credentials. `TrustServerCertificate=True` is for local development, not production.

## Structure

| Folder | Responsibility |
| --- | --- |
| `Controllers` | HTTP routes, model binding, status codes, cancellation propagation |
| `Application/Contracts` | Validated input models and explicit response DTOs |
| `Application` | Service interfaces, business rules, order workflows, mapping, repository contracts |
| `Domain` | Entities, order state and movement types |
| `Infrastructure/Repositories` | Typed EF Core queries, pagination, tracking and aggregate persistence |
| `Infrastructure/Persistence` | DbContext, entity configurations, auditing, concurrency and unit of work |
| `Infrastructure` | Central exception-to-ProblemDetails handling and logging |

One project keeps navigation easy while dependencies follow controller -> service -> repository -> DbContext. Contracts do not expose EF entities or unrestricted queryables. Services depend on interfaces and an injectable `TimeProvider`. Repositories use asynchronous queries, no-tracking list reads, stable ordering, bounded pagination, and SQL-side report aggregation.

## Endpoints

| Resource | Routes |
| --- | --- |
| Categories | `GET/POST /api/categories`; `GET/PUT/DELETE /api/categories/{id}` |
| Customers | `GET/POST /api/customers`; `GET/PUT/DELETE /api/customers/{id}` |
| Products | `GET/POST /api/products`; `GET/PUT/DELETE /api/products/{id}` |
| Inventory | `POST /api/inventory/{productId}/adjustments`; `GET /api/inventory/{productId}/movements` |
| Orders | `GET/POST /api/orders`; `GET/PUT/DELETE /api/orders/{id}` |
| Order workflow | `POST /api/orders/{id}/confirm`, `/ship`, `/cancel` |
| Reports | `GET /api/reports/inventory`, `/low-stock`, `/sales` |
| Health | `GET /health/live` (process only); `GET /health/ready` (queries the schema) |

Lists return `{ items, totalCount, page, pageSize, totalPages }`. `page` starts at 1; `pageSize` defaults to 20 and cannot exceed 100. `search` is a literal substring, up to 100 characters. Matching uses the database collation. Products also accept `categoryId` and `isActive`; orders accept `customerId` and `status`. Enum JSON values are strings; numeric body enums are not accepted.

POST creation returns 201 plus a Location header. Updates return 200; eligible deletes return 204. Invalid input is 400, missing resources 404, and duplicate identifiers, stale writes or invalid state transitions 409. Unexpected failures are logged and return sanitized ProblemDetails with a trace identifier. Database outages/schema failures return 503, never empty successful results.

## Concurrency and auditing

Each category, customer, product and order has `createdAt`, `updatedAt`, and a GUID `version`. Supply the **latest returned version** in PUT bodies, inventory adjustments and order action bodies. DELETE takes `?version=<current-guid>`. Every actual aggregate change generates a new token; reload after each successful write. Missing/empty/stale tokens cannot authorize a write. EF also checks the original token at persistence time, preventing races after the service check. Order item-only changes invalidate the order version.

Stock adjustments and order mutations run in explicit serializable transactions. SQL Server deadlocks surface as conflicts; retry the **whole HTTP operation** after reloading. Mutations are not automatically retried and repeated confirm/ship/cancel actions are not silently successful. This prevents accidental duplicate effects. SQL constraints and unique indexes provide a second boundary beyond service checks.

Audit timestamps use UTC and the injected clock; original creation timestamps are preserved. Stock movement records are append-only through this API and hold resulting balances and a reason. They intentionally retain an order identifier even if an eligible cancelled order is later deleted.

## Business rules and complex code

- Category names, customer emails and product SKUs are unique after invariant-case normalization. SKUs are stored uppercase and allow letters, digits, `_`, and `-`.
- Products start at zero stock. Use adjustments to receive inventory; balances cannot fall below reserved stock. Deactivating a product with reservations is forbidden.
- Active customers and active products are required for draft creation/update and confirmation. Customer name, shipping address, product name/SKU, and unit price are snapshotted on each draft create/update. Later catalog edits do not change an existing order unless its draft is explicitly updated.
- Drafts contain 1-100 distinct products; each line has quantity 1-10,000. Drafts do not reserve stock and can be replaced using PUT.
- `Draft -> Confirmed` reserves all required products atomically. If any product is short, **nothing** is reserved and the order remains Draft.
- `Confirmed -> Shipped` consumes both physical and reserved stock atomically. Available stock stays unchanged by shipment.
- Draft or confirmed orders can be cancelled with a reason. Confirmed cancellation releases reservations without changing physical stock. Shipped/cancelled orders cannot transition again.
- Only draft/cancelled orders can be deleted. Categories with products, customers with orders, and products with stock or order/movement history cannot be deleted; deactivate customers/products instead. Order item deletion cascades only from its owning order; other relationships are restricted.
- Prices and percentage rates have at most two decimal places. Discount is 0-50%, tax 0-30%. There is one implicit currency (no currency conversion).
- Line totals are rounded to two decimals away from zero; subtotal sums line totals. Discount is rounded on subtotal; tax is rounded on the discounted subtotal. Total = subtotal - discount + tax.
- Inventory valuation uses current product prices and active products only. Low stock means available quantity **at or below** reorder level. Sales reports count shipped orders by shipment timestamp in `[from, to)`; intervals must be increasing and at most 366 days. Empty valid reports contain zero totals.

## Practice progression

1. Simple: category/customer CRUD, field validation, response mapping, duplicate detection.
2. Intermediate: filters, pagination, product/category relationships, safe deletes, stale-write handling.
3. Complex: draft line reconciliation, snapshot prices, decimal rounding, stock reservations, atomic rollback, state transitions, concurrent writes, SQL aggregation.

Start with the full workflow in `BugProject.http`, checking stock and movement history after each action. For example, receiving 50 units, confirming an order for 2, and shipping it should produce balances `(onHand, reserved, available)` of `(50,0,50) -> (50,2,48) -> (48,0,48)`.

## Validation

```powershell
# Currently expected to fail with the two intentional build blockers:
dotnet build .\BugProject.csproj
# After resolving build blockers:
dotnet ef dbcontext info --project .\BugProject.csproj
```

Before adding the build blockers, **all 22 runtime findings were reproduced against real SQL Server LocalDB through the HTTP pipeline**, and Swagger still loaded. The final source build was checked for the two deliberate compilation failures. Verification used a uniquely named temporary database that was removed afterwards; your `StockFlow` database was not migrated or populated. These checks confirm the defects exist, not that the faulty version meets the original business requirements.

Historically, the original working baseline passed 182 assertions. That result does **not** describe this deliberately faulty edition. No persistent test project or answer-key tests were added; use the QA findings to reproduce issues and build your own regression suite.

`/health/live` can succeed without a database; `/health/ready` must fail until connectivity and the migrated schema are valid. Swagger becomes available again after the build blockers are resolved. Use the HTTP examples and the QA findings against fresh practice data to validate your repairs.
