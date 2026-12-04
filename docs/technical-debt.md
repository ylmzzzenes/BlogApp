# Technical debt

Known defects and planned refactors in the current code. Fix an item only when it is requested or approved, and update this file in the same commit.

## Security

| Item | Location | Impact |
|---|---|---|
| Passwords are stored and compared in plaintext | `UsersController.Register`/`Login`, `SeedData` | Credentials are exposed if the DB leaks |
| The `Admin` role is granted by a hardcoded email | `UsersController.Login` | Role management requires code changes |
| No antiforgery validation on any POST action | `PostsController`, `UsersController` | CSRF |
| `Create` (POST) and `AddComment` have no `[Authorize]` | `PostsController` | Anonymous requests reach code that reads user claims |
| `Edit` GET has no `[Authorize]`, and neither Edit action checks post ownership | `PostsController.Edit` | Any user can edit any post |
| `IsActive` is copied from the form for every user | `PostsController.Edit` (POST) | Non-admins can publish their own posts |
| `Post.Content` is rendered with `Html.Raw` and never sanitized | `Views/Posts/Details.cshtml` | Stored XSS |
| Seed data contains real-looking emails and shared plaintext passwords | `SeedData.cs` | Unsafe outside local development |

## Behavior defects

- The tag badges on the details page link to `/posts/tag/{url}`, but the route is `posts/tags/{tag}` (`Views/Posts/Details.cshtml`).
- The `NewPosts` view component doesn't filter on `IsActive`, so unpublished posts appear in the sidebar.
- No `HomeController`: `/` and the `UseExceptionHandler("Home/Error")` path both return 404.
- `UseStaticFiles` and seeding run after `UseRouting`/`UseAuthentication` in `Program.cs`.

## Naming refactor backlog

Work through these one item per commit (`refactor(<scope>): …`). Preserve behavior, URLs, model binding, rendered CSS and database mappings. Verify each with `dotnet build` and a manual check of the affected pages.

Done (2026-12-04): repository fields, `SeedTestData`, `AddComment` parameters, `TagColor` (PascalCase members with explicit int values, CSS through `TagColorExtensions.ToCssClassName`, which also fixed the `ınfo` class), `existingUser`, `updatedPost`, the comment script names in `Posts/Details`, and `_ViewImports.cshtml`.

Remaining:

1. Make synchronous repository writes async (`CreatePost` → `CreatePostAsync`, etc.), one repository per commit.
2. Optional, low priority: `EditPost` → `UpdatePost`, and `PostCreateViewModel`, which is also used for editing. `Image` holds a file name, but it's persisted; leave it.
3. Before touching other identifiers, check them for standard C# naming and abbreviations, and add any new findings to this list.

`.editorconfig` enforces naming with IDE1006 warnings at build time. It can't check enum members, spelling, language or word boundaries (for example `_postrepository` passes as `_camelCase`), so review those by hand.

Entity and property names currently follow the conventions. Any future rename of a persisted member needs a `RenameColumn`/`RenameTable` migration or an explicit mapping.
