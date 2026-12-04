---
paths:
  - "Data/**/*.cs"
  - "Entity/**/*.cs"
  - "Migrations/**/*.cs"
---

# Data access, entities and migrations

## Current implementation
- Each repository interface in `Data/Abstract` exposes an `IQueryable<T>` (`Posts`, `Tags`, `Comments`, `Users`) plus write methods. The EF classes in `Data/Concrete/EfCore` call `SaveChanges` inside each write.
- The model is configured in `BlogContext.OnModelCreating`:
  - `Post`–`Tag` is many-to-many through the `PostTags` join table.
  - `Comment` cascades when its post is deleted.
  - `Post.User` and `Comment.User` use `Restrict`.
- `Tag.Color` is the `TagColor` enum, stored as an int with explicit member values (keep them stable). Views render it through `TagColorExtensions.ToCssClassName()`, which maps each member to a lowercase Bootstrap color name (`bg-@(tag.Color?.ToCssClassName())`).
- `SeedData.SeedTestData` runs on every startup: `Migrate()`, then it seeds tags, users and posts if those tables are empty.

## Standards
- New reads are composed by callers on the `IQueryable`. New writes go on the interface and the EF class together.
- Every schema change gets a migration (`dotnet ef migrations add <PascalCaseName>`). Never edit a migration that may have been applied; add a new one.
- Renaming a persisted entity, property or table must keep the data: use a migration with `RenameColumn`/`RenameTable` (check the generated code is not a drop and add), or keep the old name with `[Column]`/`ToTable`.
- Renaming an enum member is safe for storage (stored as an int) but must not change its value. When adding a member, give it an explicit value and a CSS mapping.
- Seed data must stay idempotent (guard on `Any()`). Never put real personal data or real credentials in new seed records.
- Write methods should load, change and save tracked entities. Do not attach untrusted objects from forms.
- Prefer `async` repository writes in new code. Keep sync and async variants consistent within one interface.
