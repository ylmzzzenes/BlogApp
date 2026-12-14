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
| The AJAX `success` handler appends the new comment's `text`, `username` and `avatar` with a template literal, unescaped | `Views/Posts/Details.cshtml` | Self-XSS: a comment's HTML runs in the poster's browser (Razor encodes it after a reload) |
| Seed data contains real-looking emails and shared plaintext passwords | `SeedData.cs` | Unsafe outside local development |

## Behavior defects

- The tag badges on the details page link to `/posts/tag/{url}`, but the route is `posts/tags/{tag}` (`Views/Posts/Details.cshtml`).
- `Register` (POST) adds the error "Username ya da Email Kullanımda." when the username or email is taken, but then redirects to `Login`. The error is discarded, so the user sees the login page as if registration worked. It should return `View(model)` (`UsersController.Register`).
- The `Login` (POST) error says "Kullanıcı adı veya şifre yanlış" (username or password wrong), but login is by email (`UsersController.Login`).
- `Login` (POST) queries with synchronous `FirstOrDefault`, and `Profile` does too, against the async standard in `.claude/rules/controllers.md`. `UsersControllerTests` rely on that synchronous query: making it async needs the EF test-provider decision (ADR) first, or those tests will break.
- `Register` (POST) on a free username and email, and the duplicate case above, can't be unit-tested with Moq, because the action calls `FirstOrDefaultAsync` on the repository `IQueryable`. Covering them needs the same EF test-provider decision.
- A tag whose `Color` is null renders the classes `bg-` and `text-` with no color name, because `tag.Color?.ToCssClassName()` yields null (`Views/Posts/Details.cshtml`). `ToCssClassName` itself is covered by unit tests. The null case lives in the view and needs a fallback there.
- `Details` with an unknown URL returns `View(null)`. The view then throws `NullReferenceException` (500) instead of returning 404 (`PostsController.Details`).
- `Details` doesn't filter on `IsActive`, so unpublished posts are public to anyone who has the URL (`PostsController.Details`).
- `Edit` (POST) has a dead `Admin` branch: `IsActive` is already copied from the form for every user, and the branch only assigns it again. This is the cause of the "`IsActive` is copied from the form" security item (`PostsController.Edit`).
- `Edit` (POST) with invalid input shows the form again with every tag unchecked. The view checks tags against `model.Tags`, which the form doesn't post, and the selected `tagIds` are ignored (`PostsController.Edit`, `Views/Posts/Edit.cshtml`).
- `Edit` (POST) with a post ID that doesn't exist does nothing in `EfPostRepository.EditPost`, but the controller still redirects to `List` as if it worked.
- `Edit` (POST) by a non-admin unpublishes the post. `Views/Posts/Edit.cshtml` renders the `IsActive` checkbox only for admins, so for anyone else the field binds to `false`, and the controller saves it. This has the same root cause as the "`IsActive` is copied from the form" security item. `PostsControllerTests` covers only the admin path.
- `Edit` (GET) queries with synchronous `FirstOrDefault`, against the async standard. Like `Login`, its `PostsControllerTests` rely on that: making it async needs the EF test-provider decision first.
- `Create` and `Edit` don't validate the `Url` format. A URL containing `/` can't match `posts/details/{url}`, so the post's link returns 404 (`PostCreateViewModel.Url`).
- After a comment is added, the counter shows `4` instead of `4 adet yorum`: the script sets `#commentCount` to `parseInt("3 adet yorum") + 1` (`Views/Posts/Details.cshtml`).
- Minor:
  - the edit form posts to the relative `action="Edit"`, which resolves to `/posts/edit/Edit` and works only because the default route ignores the extra segment;
  - the comment AJAX call sends a `UserName` field that doesn't exist;
  - `Create` (POST) is `async` but never awaits.
- `AddComment` doesn't validate its input:
  - empty or null text is saved;
  - a post ID that doesn't exist fails on the foreign key (500);
  - unpublished posts can receive comments.
- `Create` (POST) and `AddComment` call `int.Parse(userId ?? "")`. An anonymous request throws `FormatException` (500). This follows from the missing `[Authorize]` (security table).
- `Post.Url` has no unique index and `Create` doesn't check for duplicates. Two posts can share a URL, and `Details` then shows an arbitrary one of them.
- `List` shows every post to a user with any role claim, not only `Admin` (`PostsController.List`). This is latent while `Admin` is the only role.
- `Index` has no `OrderBy`, so the order of posts isn't guaranteed.
- `AddComment` and `Create` read `DateTime.Now` directly. `PublishedOn` can't be controlled in unit tests, so `PostsControllerTests` doesn't assert it. A fix would inject `TimeProvider`.
- `Index`, `Details` and `List` (`ToListAsync`/`FirstOrDefaultAsync`) can't be unit-tested with Moq. Covering them needs the EF test-provider decision (ADR).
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
