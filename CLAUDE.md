# CLAUDE.md

BlogApp is an ASP.NET Core MVC blog (.NET 8, EF Core 8, SQL Server LocalDB). The app is one project (`BlogApp.csproj`) at the repo root, with an xUnit test project in `tests/BlogApp.Tests` (both in `BlogApp.sln`) and no CI. `BlogApp.csproj` excludes `tests\**` from its globs: keep that exclusion (ADR 0002).

## Commands

```bash
dotnet build                      # builds the app and the test project
dotnet test                       # runs the xUnit tests (tests/BlogApp.Tests)
dotnet run --launch-profile http  # http://localhost:5237; the entry point is /Posts (/ returns 404)
dotnet ef migrations add <Name>   # needs the dotnet-ef tool
dotnet ef database update
dotnet ef database drop           # destructive: ask first; the DB is re-seeded on next startup
```

The `BlogApp` connection string targets `(localdb)\MSSQLLocalDB`, so the app runs on Windows only. Source files use CRLF.

## Current architecture

- `Program.cs` registers `BlogContext`, four scoped repositories, and cookie auth (`LoginPath = /Users/Login`). Every startup runs `SeedData.SeedTestData`, which applies pending migrations and seeds empty tables.
- Repositories: interfaces in `Data/Abstract` expose `IQueryable<T>` plus write methods, and the EF classes in `Data/Concrete/EfCore` call `SaveChanges` per write. Controllers and view components compose reads; writes go through repositories.
- Auth is custom cookie claims, not Identity: `NameIdentifier`=UserId, `Name`=UserName, `GivenName`=Name, `UserData`=avatar file. The `Admin` role comes from one hardcoded email in `UsersController.Login`, which matches a seeded user (use seeded users to log in locally; set their password with `dotnet user-secrets set "SeedData:UserPassword" "<password>"` before the first run).
- Custom routes come before the default one: `posts/details/{url}`, `posts/tags/{tag}`, `profile/{username}`.
- Front end: Bootstrap 5, Bootstrap Icons, jQuery and TinyMCE from CDNs. `Post.Content` is HTML. Images are file names under `wwwroot/img`.

Known defects and the naming-refactor backlog are in `docs/technical-debt.md`. Read it before changing auth, posts, tags or identifiers. Current behavior there is not a pattern to copy.

## Standards

Detailed rules load per area from `.claude/rules/` (controllers, data, views, view models, tests).

- Keep the existing MVC + repository architecture. No new layers, patterns or packages without a concrete need.
- Put security, maintainability, testability and performance ahead of cleverness.
- **C# naming**:
  - Types, methods, properties, events, constants and enum members: PascalCase.
  - Interfaces: an `I` prefix.
  - Parameters and locals: camelCase.
  - Private fields: `_camelCase`.
  - Async methods: an `Async` suffix, except controller actions (MVC strips the suffix from action names).
  - All identifiers are descriptive English: no abbreviations, no Turkish. UI text stays in Turkish.
- **Renaming existing identifiers** follows the planned backlog in `docs/technical-debt.md`. Do one item per commit, and preserve behavior, URLs/routes, model-binding names, rendered CSS classes and database mappings (add a migration or an explicit mapping when a persisted name changes).

## Workflow

- Commits follow Conventional Commits 1.0.0: `type(scope): description`.
  - Write the description in English, in the imperative mood ("add", not "added").
  - Aim for 72 characters or fewer.
  - Make one logical change per commit.
  - Scopes: `posts`, `tags`, `comments`, `auth`, `users`, `db`, `seed`, `ui`, `layout`, `docs`.
- Verify before reporting done: `dotnet build` with no new warnings, `dotnet test` passing, plus running the affected pages when behavior or UI changed. State what was verified and what was not. Never fabricate verification results or metrics.
- Testing:
  - When you change behavior that can be unit-tested, add or update tests in `tests/BlogApp.Tests` in the same change.
  - Report a failing test as a failure. Don't change production code just to make a test pass, and don't weaken or skip a test for that reason.
  - Unit tests must not need LocalDB, the web host or network access.
- Get explicit approval before: architectural changes, commits, pushes, destructive database operations, and history rewrites.
- Documentation:
  - Architectural decisions go in `docs/decisions/NNNN-title.md` (context, decision, consequences).
  - Significant AI-assisted changes go in `docs/ai-assisted-development.md` (date, change, verification).
  - Known issues go in `docs/technical-debt.md`. Update it when you fix or find one.
