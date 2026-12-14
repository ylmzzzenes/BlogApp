# 0003. Use SQLite in-memory for EF Core-backed tests

- **Status:** Accepted
- **Date:** 2026-12-15
- **Deciders:** Project developer (decision owner, approved 2026-12-15); the AI assistant (Claude Code) proposed the option

## Context

Controllers compose their reads on the repository `IQueryable` and end them with EF Core's async operators (`ToListAsync`, `FirstOrDefaultAsync`), as ADR 0001 keeps. A Moq `IQueryable` built from a list can't run those operators. As a result, these have no tests:

- `PostsController.Index`, `Details` and `List`;
- the `UsersController.Register` (POST) paths;
- `EfPostRepository.EditPost` (it replaces a post's tags);
- any action whose query is made async later. `Edit` (GET), `Edit` (POST) and `Login` are kept synchronous partly for this reason (`docs/technical-debt.md`).

`.claude/rules/tests.md` forbids faking an async query provider by hand, and using `BlogContext` with a real provider without an ADR. CLAUDE.md says unit tests must not need LocalDB, the web host or network access.

`BlogContext` has no SQL Server-specific configuration. The SQL Server details (identity columns, `nvarchar(max)`) come from the provider's conventions and the migrations. The LocalDB server collation is `SQL_Latin1_General_CP1_CI_AS`, which is case-insensitive. The `BlogApp` database uses that default.

## Decision

- Add `Microsoft.EntityFrameworkCore.Sqlite` to `tests/BlogApp.Tests` only, at the same version as the app's EF Core packages (8.0.0). Upgrade it together with them.
- Database-backed tests use a SQLite in-memory database:
  - A `TestDatabase` helper in `tests/BlogApp.Tests/TestSupport/` opens a `SqliteConnection` to `DataSource=:memory:` and keeps it open for one test, because the database lives as long as the connection.
  - It creates the schema from the model with `EnsureCreated()`, not from the migrations.
  - It hands out new `BlogContext` instances on that connection, and implements `IDisposable`.
- Each test gets its own database. xUnit creates a new class instance per test, so the constructor creates it and `Dispose` closes it.
- Arrange and Act use **separate** `BlogContext` instances. A single context would fill navigation properties from entities it already tracks, so a missing `Include` would go unnoticed.
- Tests build only the data they need. They don't use `SeedData` or the real data. Required relations apply: a `Post` needs a `User`, and a `Comment` needs a `Post` and a `User`.
- Tests use the real EF repositories (`EfPostRepository` and the others) on that context, with no mocks for queries. Moq stays the tool for the existing mock-based tests.
- Naming and placement:
  - repository tests mirror the app (`Data/Concrete/EfCore/EfPostRepositoryTests.cs`);
  - controller tests that need the database go in a separate class, `<Controller>DatabaseTests` (`Controllers/PostsControllerDatabaseTests.cs`), so the mock-based `<Controller>Tests` setup stays as it is.
- Tests don't assert behavior that depends on the provider: case sensitivity, collation, or order without an `OrderBy`. Compare results without case or order assumptions where the app defines none, and use the stored case in queries.

## Alternatives considered

- **EF Core InMemory provider.** Not relational: it enforces no foreign keys, and it evaluates queries as LINQ to Objects. Microsoft advises against it for testing. It would hide failures such as a comment for a post that doesn't exist.
- **A hand-written async `IQueryable` fake.** Forbidden by `.claude/rules/tests.md`. It tests the fake, not EF's query translation.
- **Moving queries into repository methods and mocking them.** That changes where reads are composed (ADR 0001), and the repositories would still need database tests.
- **LocalDB or a SQL Server container.** Closest to production, but Windows-only or dependent on Docker and a network, and slower. CLAUDE.md rules it out for unit tests. It remains an option for later integration tests, with their own ADR.

## Consequences

**Positive**

- The async queries, `Include`/`ThenInclude`, filtering and foreign keys run through EF Core's real relational pipeline. LINQ that can't be translated fails in a test.
- No external dependencies. Tests stay fast and run anywhere `dotnet test` runs.
- Unblocks the step 2 and 3 tests in the `PostsController` plan, the `Register` paths, and later async conversions.

**Negative / accepted trade-offs**

- SQLite is not SQL Server:
  - text comparison is case-sensitive in SQLite and case-insensitive in the app's database (for example `Details("php")` finds the `PHP` post only on SQL Server);
  - type affinity and some functions differ.

  Tests that depend on these differences are out of scope.
- The schema comes from the model, not the migrations, so these tests don't check the migrations. Keep running `dotnet ef migrations has-pending-model-changes` for schema changes.
- The test project gets one more package and its native SQLite library (`SQLitePCLRaw`). The app's dependencies don't change.
- `.claude/rules/tests.md` must be updated to allow this provider under these rules.

ADR 0001 stays in effect: the application architecture doesn't change.
