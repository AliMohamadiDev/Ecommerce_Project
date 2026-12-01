# Lampshade E-commerce

A modular ASP.NET Core Razor Pages e-commerce sample with separate Account, Blog, Comment, Discount, Inventory and Shop modules.

## Runtime and dependencies

- .NET 6 SDK (the existing solution and package references still target .NET 6)
- SQL Server or SQL Server LocalDB
- A ZarinPal merchant account only when testing the gateway flow
- dotnet-ef 6.x for database migrations

Install the matching EF tool if it is not already installed:

~~~bash
dotnet tool install --global dotnet-ef --version 6.0.8
~~~

## Configure local settings

The committed settings contain only local development defaults and a placeholder merchant ID. Do not put real credentials or production connection strings in source control.

Set the database connection string using user-secrets:

~~~bash
dotnet user-secrets init --project ServiceHost/ServiceHost.csproj
dotnet user-secrets set "ConnectionStrings:LampshadeDB" "Server=(localdb)\\MSSQLLocalDB;Database=Lampshade;Trusted_Connection=True;TrustServerCertificate=True;" --project ServiceHost/ServiceHost.csproj
~~~

For a real gateway integration, configure these values outside source control:

~~~bash
dotnet user-secrets set "Payment:method" "sandbox" --project ServiceHost/ServiceHost.csproj
dotnet user-secrets set "Payment:siteUrl" "https://localhost:5001" --project ServiceHost/ServiceHost.csproj
dotnet user-secrets set "Payment:merchant" "<your-merchant-id>" --project ServiceHost/ServiceHost.csproj
~~~

The callback URL must be reachable from the payment provider for end-to-end payment tests. A provider cannot reach your machine's localhost address; use a secure, publicly reachable development tunnel or staging host for that test.

## Restore and build

Run from the solution root:

~~~bash
dotnet restore Lampshade.sln
dotnet build Lampshade.sln
~~~

## Apply database migrations

All contexts use the configured LampshadeDB connection string. Run each command from the solution root. The two final commands also apply the new order-payment metadata and inventory idempotency migrations.

~~~bash
dotnet ef database update --project AccountManagement.Infrastructure.EFCore/AccountManagement.Infrastructure.EFCore.csproj --startup-project ServiceHost/ServiceHost.csproj --context AccountContext
dotnet ef database update --project BlogManagement.Infrastructure.EFCore/BlogManagement.Infrastructure.EFCore.csproj --startup-project ServiceHost/ServiceHost.csproj --context BlogContext
dotnet ef database update --project CommentManagement.Infrastructure.EFCore/CommentManagement.Infrastructure.EFCore.csproj --startup-project ServiceHost/ServiceHost.csproj --context CommentContext
dotnet ef database update --project DiscountManagement.Infrastructure.EFCore/DiscountManagement.Infrastructure.EFCore.csproj --startup-project ServiceHost/ServiceHost.csproj --context DiscountContext
dotnet ef database update --project InventoryManagement.Infrastructure.EFCore/InventoryManagement.Infrastructure.EFCore.csproj --startup-project ServiceHost/ServiceHost.csproj --context InventoryContext
dotnet ef database update --project ShopManagement.Infrastructure.EFCore/ShopManagement.Infrastructure.EFCore.csproj --startup-project ServiceHost/ServiceHost.csproj --context ShopContext
~~~

The inventory migration checks for duplicate order reductions before creating its filtered unique index. If it stops with a duplicate-history error, inspect and reconcile the affected InventoryOperations rows before retrying; do not delete history blindly.

## Run

~~~bash
dotnet run --project ServiceHost/ServiceHost.csproj
~~~

The launch profile uses HTTPS on https://localhost:5001. Swagger is enabled only in Development.

## Implementation notes and remaining work

- The cart cookie is treated as untrusted input. Only product IDs and quantities are read from it; prices, discounts, titles and pictures are rebuilt from server-side data at checkout.
- Public registration always assigns the normal customer role on the server. Role selection is reserved for administrative user creation.
- Payment callbacks validate the gateway authority against the authority stored on the matching order. The callback is intentionally anonymous because the browser session may not survive a gateway redirect.
- Inventory reductions for paid orders use the order ID as an idempotency key. A filtered unique index prevents a duplicate reduction for the same inventory item and order.
- This change does not yet implement a full reservation/locking strategy for two different orders competing for the last unit at the same instant. For high-volume production use, add database-level concurrency control and transactional stock reservation.
- Existing monetary properties still use double. A safe migration to decimal needs a separate schema and data-conversion plan.
- Article descriptions are rendered encoded in the view as a safe default. If rich HTML article content is required, add a vetted HTML sanitizer and render only the sanitized output.
- The repository currently has no automated test project. Exercise account registration/login, inventory adjustments, cash orders, gateway callbacks, duplicate callbacks, cart tampering, and comment submission in a staging database before production use.


## Source and test layout

All .NET application projects are under `src/`. Automated tests live under `tests/` and are included in `Lampshade.sln`:

- `Ecommerce.UnitTests`: domain behavior, application services, password hashing, slug generation, and cart calculations.
- `Ecommerce.IntegrationTests`: relational persistence tests against SQL Server in Docker using Testcontainers. These tests exercise EF Core mappings, relationships, and round-trip persistence.
- `Ecommerce.ArchitectureTests`: dependency rules that keep domain assemblies independent from EF Core, infrastructure, presentation, and ASP.NET Core.

## Running tests

The solution targets .NET 6. Restore and build from the repository root:

```bash
dotnet restore Lampshade.sln
dotnet build Lampshade.sln --configuration Release
```

Run all test categories:

```bash
dotnet test Lampshade.sln --configuration Release
```

The integration test project starts a SQL Server 2022 container. Docker must be running and able to pull `mcr.microsoft.com/mssql/server:2022-latest`.

Generate Cobertura coverage files locally:

```bash
dotnet test Lampshade.sln --configuration Release --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory TestResults
dotnet tool restore
dotnet reportgenerator "-reports:TestResults/**/coverage.cobertura.xml" "-targetdir:coverage" "-reporttypes:Html;Cobertura;TextSummary"
```

GitHub Actions runs restore, build, all test projects, and combines coverage reports into a downloadable workflow artifact. EF Core migrations and generated files are excluded from coverage measurement. Coverage is reported separately from pass/fail: thresholds should be introduced per business-critical assembly once the baseline is measured, rather than hiding untested code behind an arbitrary repository-wide threshold.

## Test strategy and extension rules

Prefer unit tests for deterministic domain and application behavior. Use real SQL Server integration tests for provider-specific query translation, relational constraints, migrations, and transaction/concurrency behavior; EF Core InMemory is used only for isolated query-service tests and is not considered a substitute for relational integration coverage. Keep architecture rules in their own test project so dependency violations fail CI even when business tests pass.

When adding a module, add domain/application tests beside the corresponding category in `Ecommerce.UnitTests`, persistence tests in `Ecommerce.IntegrationTests`, and dependency constraints in `Ecommerce.ArchitectureTests`. Use unique database names per integration test and never rely on a developer's local database or credentials.


The unit-test suite also covers account registration/login/password flows, article and article-category application guards, comment moderation, and colleague/customer discount application behavior. These application tests use isolated mocks and assert that rejected operations do not write to repositories or invoke external services.


### SQL Server comment-thread relationship

Top-level comments keep `ParentId = 0`; reply comments store the parent's ID. The parent reference is application-managed rather than a required self-referencing SQL foreign key. The legacy self-FK conflicted with the zero sentinel and SQL Server's multiple-cascade-path restrictions. Migration `20261201180000_CommentParentReferenceIsApplicationManaged` removes that legacy FK while preserving existing `ParentId` values and index. Apply this migration to existing databases before deploying the new model.
