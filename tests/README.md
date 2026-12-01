# Automated testing

## Projects

- `Ecommerce.UnitTests`: fast and deterministic tests for domain aggregates, application services, framework helpers, and query services.
- `Ecommerce.IntegrationTests`: relational tests against SQL Server 2022 started by Testcontainers. These tests are intended for EF Core mappings, SQL Server query behavior, constraints, transaction boundaries, and migration behavior.
- `Ecommerce.ArchitectureTests`: executable dependency rules for Onion Architecture boundaries.

## Naming and structure

Mirror the production module or concern in the test namespace and folder. Name test classes after the production type (for example, `OrderApplicationTests`) and test methods using:

`MethodName_WhenCondition_ExpectedBehavior`

Prefer one observable behavior per test. Use Arrange / Act / Assert. Use `[Theory]` for input partitions and boundary cases.

## Which test type to use

1. **Domain rule:** instantiate the aggregate directly; do not mock entities or use a database.
2. **Application orchestration:** mock repository and gateway boundaries, capture persisted aggregates where useful, and verify both outcomes and absence of side effects on rejected commands.
3. **EF Core and SQL behavior:** use SQL Server Testcontainers. The InMemory provider is suitable only for isolated tests where SQL translation and relational constraints are not under test.
4. **Architecture:** enforce module and dependency boundaries without starting the application.

## Integration-test isolation

Each SQL Server integration test creates a uniquely named database and drops it during fixture disposal. Do not share a database between tests, use a developer's local connection string, or place credentials in source control. Docker must be running locally.

## Coverage

Tests collect Cobertura data with Coverlet. GitHub Actions combines all reports and publishes HTML, Cobertura, and text-summary outputs as a workflow artifact. EF Core migration files, build output, and generated files are excluded from coverage measurement.

Coverage thresholds are not yet a quality gate: measure the initial report first, then introduce thresholds for business-critical assemblies separately. Increase coverage by testing observable decisions and edge cases, not by executing lines without meaningful assertions.

## Useful commands

```bash
dotnet test tests/Ecommerce.UnitTests/Ecommerce.UnitTests.csproj --configuration Release
dotnet test tests/Ecommerce.ArchitectureTests/Ecommerce.ArchitectureTests.csproj --configuration Release
dotnet test tests/Ecommerce.IntegrationTests/Ecommerce.IntegrationTests.csproj --configuration Release
dotnet test Lampshade.sln --configuration Release --collect:"XPlat Code Coverage" --settings tests/coverage.runsettings --results-directory TestResults
dotnet tool restore
dotnet reportgenerator "-reports:TestResults/**/coverage.cobertura.xml" "-targetdir:coverage" "-reporttypes:Html;Cobertura;TextSummary"
```


### SQL Server comment-thread relationship

Top-level comments keep `ParentId = 0`; reply comments store the parent's ID. The parent reference is application-managed rather than a required self-referencing SQL foreign key. The legacy self-FK conflicted with the zero sentinel and SQL Server's multiple-cascade-path restrictions. Migration `20261201180000_CommentParentReferenceIsApplicationManaged` removes that legacy FK while preserving existing `ParentId` values and index. Apply this migration to existing databases before deploying the new model.
