# 0001. Retain the existing MVC and repository architecture

- **Status:** Accepted
- **Date:** 2026-12-04
- **Deciders:** Project developer (decision owner); the AI assistant (Claude Code) gave input during the codebase review

## Context

BlogApp is a single-project ASP.NET Core MVC application (.NET 8, EF Core 8, SQL Server LocalDB). Its current structure is:

- Controllers and view components get repositories through constructor injection.
- Repository interfaces in `Data/Abstract` expose `IQueryable<T>` plus write methods. The EF Core implementations in `Data/Concrete/EfCore` call `SaveChanges` on each write.
- Reads are composed in controllers and view components on the repository `IQueryable` (`Include`, `Where`, `ToListAsync`). Writes go through repository methods.
- Authentication uses custom cookie claims, not ASP.NET Core Identity.

The project was being prepared for AI-assisted development by documenting conventions (`CLAUDE.md`, `.claude/rules/`), enforcing naming at build time (`.editorconfig`) and refactoring names. That raised the question of whether to restructure the code at the same time, for example by adding a service layer, CQRS/mediator handlers, a Unit of Work, or replacing the repositories with direct `DbContext` use.

Relevant constraints:

- The application is small: four entities, four repositories and two controllers with actions.
- There is no test project and no CI. `dotnet build` and manual page checks are the only verification available.
- Known defects are mostly security and behavior issues, not structural ones (see `docs/technical-debt.md`).
- The naming refactor has to preserve behavior, routes, model binding, rendered CSS and database mappings.

## Decision

Keep the existing MVC + repository architecture unchanged:

- Do not add new layers, patterns or packages without a concrete, documented need.
- New code follows the existing pattern: repositories for writes, `IQueryable` composition for reads.
- Fix improvements and defects inside the current structure, tracked in `docs/technical-debt.md`.
- Any future architectural change needs explicit developer approval and a new ADR in this folder.

This rule is recorded in `CLAUDE.md` ("Standards") and in the path-specific rules under `.claude/rules/`.

## Consequences

**Positive**

- Refactoring changes stay small and reviewable: renames and fixes don't mix with structural churn.
- Each change can still be verified with the tools available (build plus manual checks), with no test suite.
- AI-assisted changes follow one documented pattern, which lowers the risk of inconsistent designs across sessions.

**Negative / accepted trade-offs**

- Exposing `IQueryable<T>` leaks EF Core query concerns into controllers and view components. Query logic is not centralized or unit-testable in isolation.
- `SaveChanges` runs on each repository write, so a multi-step operation is not one transaction.
- Business rules (for example post-ownership checks, which are currently missing) will live in controllers until a concrete need justifies a service layer.

**Follow-up**

- Reconsider this decision when a test project is added, when one transaction has to span several repositories, or when controller logic grows enough to justify extracting services. Record the change as a new ADR that supersedes this one.
