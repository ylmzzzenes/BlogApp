# 0002. Add a minimal xUnit test project

- **Status:** Accepted
- **Date:** 2026-12-05
- **Deciders:** Project developer (decision owner); the AI assistant (Claude Code) proposed the setup

## Context

Until now, `dotnet build` and manual page checks were the only verification (see ADR 0001). The project needs unit tests, starting with pure code that has no dependencies (`TagColorExtensions.ToCssClassName`).

Relevant constraints:

- `BlogApp.csproj` is at the repository root and uses the SDK's default globs (`**/*.cs` and content files). Any project placed under the root, including its generated `obj/*.cs` files, would also be compiled into the app unless it is excluded.
- The app targets `net8.0`, but the installed SDK is newer. `dotnet new xunit` from that SDK scaffolds a newer target framework.
- ADR 0001 rules out new layers, patterns or packages without a concrete need.

## Decision

- Add one test project, `tests/BlogApp.Tests` (`net8.0`), to `BlogApp.sln` under a `tests` solution folder. It references `BlogApp.csproj` directly.
- Exclude `tests\**` from `BlogApp.csproj` (`Compile`, `Content`, `EmbeddedResource`, `None`).
- Use only three packages:
  - `Microsoft.NET.Test.Sdk`: the test host and the build targets that `dotnet test` needs.
  - `xunit` (v2): the framework, with `[Fact]`, `[Theory]`, `[InlineData]` and `Assert`.
  - `xunit.runner.visualstudio`: the adapter that discovers and runs the tests.
- No assertion, mocking or coverage libraries until a test needs one.
- Test files mirror the app folders (`Entity/TagColorExtensionsTests.cs`). Tests use Arrange–Act–Assert and are named `Method_Scenario_ExpectedResult`.
- Expected values come from the intended behavior (for example Bootstrap's theme color names), not from the current implementation.

## Consequences

**Positive**

- `dotnet test` at the repository root runs the suite. `dotnet build` builds both projects.
- The app's build and published output are unchanged.
- The test project uses the same `.editorconfig` naming rules (`EnforceCodeStyleInBuild`).

**Negative / accepted trade-offs**

- The test tree sits inside the app's project folder, so the exclusion in `BlogApp.csproj` must stay. Removing it breaks the build with duplicate generated attributes.
- Code that depends on `IQueryable` repositories, controllers or EF Core is not covered yet. Testing it will need further decisions (for example an in-memory or SQLite provider), recorded as new ADRs.

ADR 0001 stays in effect: adding tests does not change the application architecture.
