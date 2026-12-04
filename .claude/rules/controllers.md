---
paths:
  - "Controllers/**/*.cs"
  - "ViewComponents/**/*.cs"
  - "Program.cs"
---

# Controllers, view components and startup

## Current implementation
- Controllers get repositories through constructor injection and compose EF queries on the repository `IQueryable` (`Include`, `Where`, `ToListAsync`).
- Read the current user with `User.FindFirstValue(ClaimTypes.NameIdentifier)` (UserId), `ClaimTypes.Name` (UserName), `ClaimTypes.GivenName` and `ClaimTypes.UserData` (avatar).
- `PostsController.AddComment` returns JSON for the jQuery AJAX call on `Posts/Details`.
- In `Program.cs`, `UseStaticFiles` and `SeedData` run after `UseRouting` and `UseAuthentication`. Check the order when adding middleware.

## Standards
- Protected operations (actions that create, change or delete data, or show non-public data) require authentication (`[Authorize]`) and authorization. Intentionally anonymous actions, such as login, registration and public post pages, stay open; when a controller has class-level `[Authorize]`, mark them `[AllowAnonymous]`.
- Apply ownership or role checks where relevant: a user changes only their own data unless their role allows more. Enforce these checks on the server. Never trust `UserId`, `IsActive` or role-related fields from the form.
- POST actions validate antiforgery tokens (`[ValidateAntiForgeryToken]`, or a global `AutoValidateAntiforgeryToken` filter after approval). AJAX calls must send the token.
- Check `ModelState.IsValid` before writing. Return `NotFound()` for missing entities and `Forbid()` for unauthorized access to an existing entity.
- Use `async` EF calls (`ToListAsync`, `FirstOrDefaultAsync`). Use `AsNoTracking()` for read-only queries, and `Include` only the navigations the view needs.
- Keep persistence logic (reusable queries, writes, `SaveChanges`) in repositories.
- Do not move business logic (authorization decisions, workflow rules such as who may publish) into repositories merely to keep controllers thin; it can stay in the action.
- Extract business logic into a service only when there is a concrete need (for example, duplication across controllers or logic worth testing in isolation) and the change is approved.
- Renaming an action, controller or route parameter changes URLs and binding. Update routes, links, forms and AJAX calls together, or keep the old name with `[ActionName]`.
