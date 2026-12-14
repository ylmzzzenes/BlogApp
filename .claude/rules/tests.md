---
paths:
  - "tests/**/*.cs"
  - "tests/**/*.csproj"
---

# Tests

## Current implementation
- One test project: `tests/BlogApp.Tests/BlogApp.Tests.csproj` (`net8.0`, xUnit v2). It is in `BlogApp.sln` under the `tests` solution folder and references `../../BlogApp.csproj`.
- Packages: `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio`, `Moq` (4.20.72) and `Microsoft.EntityFrameworkCore.Sqlite` (8.0.0, the app's EF Core version; ADR 0003). `Xunit` is a global using in the csproj. There is no assertion or coverage library.
- `BlogApp.csproj` excludes `tests\**` from its globs. Without that exclusion the app compiles the test files and fails with CS0579 (duplicate attributes). Keep it (ADR 0002).
- The test project enforces the root `.editorconfig` at build time (`EnforceCodeStyleInBuild`), so IDE1006 naming warnings apply to test code.
- Existing tests:
  - Mock-based: `Entity/TagColorExtensionsTests.cs`, `Controllers/UsersControllerTests.cs`, `Controllers/PostsControllerTests.cs` and `Models/PostCreateViewModelTests.cs`.
  - Database-backed (SQLite in-memory): `Controllers/PostsControllerDatabaseTests.cs`, `Data/Concrete/EfCore/EfPostRepositoryTests.cs` and `ViewComponents/NewPostsTests.cs`. A type tested only against the database keeps the `<TypeUnderTest>Tests` name.

  All paths are under `tests/BlogApp.Tests/`.
- `TestSupport/TestDatabase.cs` gives each test its own SQLite in-memory database: `Seed(...)` to arrange, `CreateContext()` to act and check.
- Action attributes (`[Authorize]`, `[HttpPost]`) are checked with reflection in the controller tests. Whether sign-in redirects actually work needs an integration test.
- Controller tests build the controller directly. They set `ControllerContext.HttpContext` to a `DefaultHttpContext` whose `RequestServices` returns a mocked `IAuthenticationService` (that's where `SignInAsync`/`SignOutAsync` resolve it), and they set `TempData` (`View()` reads it) and `Url` (`RedirectToAction()` reads it) explicitly. See `UsersControllerTests`.

## Standards

### Structure and naming
- Mirror the app's folders and namespaces: tests for `Entity/TagColorExtensions.cs` go in `tests/BlogApp.Tests/Entity/TagColorExtensionsTests.cs`, in namespace `BlogApp.Tests.Entity`. Name the class `<TypeUnderTest>Tests`. A controller's database-backed tests go in a separate `<Controller>DatabaseTests` class, so the mock-based setup stays separate. Repository tests are always database-backed and keep the `<TypeUnderTest>Tests` name. Shared helpers go in `TestSupport/`.
- Name test methods `Method_Scenario_ExpectedResult`, with every segment in PascalCase (for example `ToCssClassName_UndefinedValue_ReturnsEmptyString`). Names state behavior, not implementation details. Async test methods end with `Async` (IDE1006 enforces it), for example `Login_InvalidModelState_ReturnsViewWithSameModelWithoutQueryingUsersAsync`.
- Identifiers are English. Turkish appears only in expected UI strings.

### xUnit
- Use `[Fact]` for a single case and `[Theory]` with `[InlineData]` for the same behavior over several inputs. Use `[MemberData]` only when the values can't be attribute constants.
- One behavior per test method. Don't put loops of unrelated asserts in a `[Fact]`. Checking a property of every enum member (`Enum.GetValues<T>()` with `Assert.All`) is a valid single behavior.
- Use the constructor for shared setup, and `IDisposable` for cleanup. xUnit creates a new class instance per test, so don't keep state in `static` fields.
- Don't depend on test order or on output from another test.

### Arrange–Act–Assert
- Mark the `// Arrange`, `// Act` and `// Assert` sections. When the inputs come from `[InlineData]`, say so in the Arrange comment.
- The Act section is one call to the unit under test. Exception assertions combine Act and Assert (`Assert.Throws<T>(() => ...)`); label that section `// Act and assert`.

### Isolation
- Unit tests don't touch SQL Server/LocalDB, `SeedData`, the file system (`wwwroot/img`), the network or the system clock. Pass time or other environment values in as inputs instead.
- Don't start the web host (`WebApplicationFactory`, `Program`). Startup runs migrations and seeding against LocalDB. Integration tests need an approved ADR first.
- Use `BlogContext` only through `TestDatabase` (SQLite in-memory, ADR 0003). Never point it at SQL Server/LocalDB, and don't use the EF InMemory provider.
- Database-backed tests:
  - Arrange with `Seed`, and act and check with separate contexts from `CreateContext()`. A single context fills navigation properties from tracked entities and hides a missing `Include`.
  - Build only the data the test needs, including the required relations (a `Post` needs a `User`). Use `example.com` emails and no real personal data.
  - SQLite compares text case-sensitively and the app's SQL Server collation doesn't. Use the stored case in queries, and don't assert case-dependent behavior. Without an `OrderBy`, compare results without order (`.Order()` on the IDs).
  - The schema comes from `EnsureCreated()`, not the migrations. Migrations stay covered by `dotnet ef migrations has-pending-model-changes`.

### Moq
- Moq is the approved mocking library. Keep it at 4.20.2 or later.
- Mock the interfaces in `Data/Abstract` (`IPostRepository` and the others) only to test the caller's use of their write methods (`Verify` calls and arguments), or to supply simple synchronous `IQueryable` data.
- A Moq `IQueryable` built from `List<T>.AsQueryable()` doesn't support EF async operators: `ToListAsync` and `FirstOrDefaultAsync` throw `InvalidOperationException`. Don't fake an async query provider by hand. Test those actions as database-backed tests with the real EF repositories instead.
- Never mock the type under test, entities, view models or extension methods. Prefer real objects when they're simple to build.
- Use `MockBehavior.Default`. Verify only the interactions that are part of the expected behavior, not every call.

### Meaningful assertions
- Assert exact expected values (`Assert.Equal(expected, actual)` with expected first). Don't use only `Assert.NotNull` or `Assert.True(result != null)` when a value can be checked.
- Take expected values from the specification or contract, not from the current code. For example, CSS names come from Bootstrap's theme colors, and routes come from `Program.cs`.
- Assert exception types precisely with `Assert.Throws<T>`. Check the parameter name or message only when it's part of the contract.
- Every test needs at least one assertion, or a Moq `Verify`.

### Edge cases
- Consider each of these where it applies: null and nullable inputs (`Tag.Color` is `TagColor?`), empty strings and collections, boundary values, undefined enum values (`(TagColor)99`), default values, Turkish characters (`ı`, `İ`, `ş`) in text or URLs, and duplicates.
- When an edge case's expected behavior isn't defined anywhere, don't encode a guess. Ask, or record the chosen contract in the test comment and the change log.

### Test integrity
- Never change production behavior just to make a test pass. Never weaken, delete or skip a correct test to get a green run.
- A test that exposes a real defect is reported. Fix the defect if it's in scope; otherwise log it in `docs/technical-debt.md`. `[Fact(Skip = "...")]` needs a reason that links to the technical-debt entry.
- Don't write tautological tests that recompute the expected value with the same logic as the implementation.
- Each new test must be able to fail. Where practical, break the implementation briefly and confirm the test fails. Restore with `git checkout -- <file>`, not by rewriting the file, which can drop the UTF-8 BOM.

### Verification
- From the repo root, run `dotnet build` (both projects, no new warnings) and `dotnet test` (all pass).
- When the test project's references or the `tests\**` exclusion change, also run `dotnet build BlogApp.csproj` and `dotnet build tests/BlogApp.Tests/BlogApp.Tests.csproj` separately.
- Report the passed, failed and skipped counts from the actual output. The output is in Turkish: "Başarılı" means passed, "Başarısız" means failed, "Atlanan" means skipped. Never report results for tests that weren't run.
