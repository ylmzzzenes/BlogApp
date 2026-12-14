# AI-assisted development log

This log records significant changes made with an AI coding assistant (Claude Code) in BlogApp. Each entry separates what the assistant did, what the developer decided, how the result was verified, and what remains unverified.

## Conventions used in this log

- **Verified (log update):** reproduced on 2026-12-04, when this log was written, with the command shown.
- **Reported by developer:** a result the developer stated. It was not reproduced when this log was written.
- **Not recorded:** neither the repository nor the session notes say who did the step. Nothing is assumed.
- The work from 2026-12-04 was committed as separate Conventional Commits with developer approval (see [Commit status](#commit-status)).

## Summary of verified outcomes

| Metric | Before | After | Evidence |
|---|---|---|---|
| IDE1006 (naming) warnings | 2 | 0 | Before: reported by developer. After: verified (log update) |
| Total build warnings | 3 | 1 | Before: reported by developer. After: verified (log update) |
| Build errors | — | 0 | Verified (log update) |
| Pending EF Core model changes | — | None | Verified (log update) |
| Comment submission (AJAX POST) | — | Works | Manually tested by the developer (reported) |
| Commit messages following Conventional Commits | Not recorded | 37 of 37 | Verified (log update) with `git log` |

The remaining warning is `CS8604` (possible null argument to `new Claim(...)`) in `Controllers/UsersController.cs`, line 77. It predates this work and is outside the naming rules.

Commands used for the "after" values:

```bash
dotnet build --no-incremental                        # 1 warning, 0 errors, no IDE1006
dotnet ef migrations has-pending-model-changes       # "No changes have been made to the model since the last migration."
```

---

## 2026-12-02: Conventional Commit history standardization

**Change.** The existing commit history was rewritten so every message follows Conventional Commits 1.0.0 (`type(scope): description`) in English and the imperative mood. The original messages were free-form Turkish sentences, for example "Post güncelleme sayfası eklendi." became `feat(posts): add post edit page`. The scopes match the list in `CLAUDE.md` (`posts`, `tags`, `comments`, `auth`, `users`, `db`, `seed`, `ui`, `layout`). The rewrite kept the original author dates.

**Attribution.**
- AI contribution: Not recorded.
- Human decision: Not recorded. The developer owns the repository and its remote.

**Verification (log update).**
- The rewritten branch and the backup have the same number of commits: `git rev-list --count` gives 37 for each.
- The final source tree is unchanged: `master^{tree}` and `backup/master-original^{tree}` are the same object, and `git diff --stat backup/master-original master` is empty. Only the messages changed, not the code.
- The original history is kept on the local branch `backup/master-original`.
- The remote-tracking ref `origin/master` points to the rewritten head (`d32bc56`).

**Limitations.** A history rewrite changes every commit hash, so other clones need to re-sync. The backup branch is local only.

---

## 2026-12-04: Decision to retain the MVC + repository architecture

**Change.** The existing architecture is kept as is, with no new service layer, mediator, Unit of Work or extra packages. Full rationale: [ADR 0001](decisions/0001-retain-mvc-and-repository-architecture.md).

**Attribution.**
- Human decision: the developer, who owns all architectural decisions (`CLAUDE.md`, "Workflow").
- AI contribution: reviewed the current structure and wrote it up in `CLAUDE.md`, `.claude/rules/` and the ADR.

**Verification.** None needed beyond documentation: no code changed as a result of this decision.

---

## 2026-12-02 to 2026-12-04: CLAUDE.md and path-specific rules

**Change.** Added project instructions for the AI assistant:

- **`CLAUDE.md`:** commands, the current architecture, C# naming standards, renaming rules (preserve routes, model binding, CSS and DB mappings), commit conventions, and approval gates. Commits, pushes, architectural changes, destructive database operations and history rewrites all need explicit developer approval.
- **`.claude/rules/`:** rules that load per area based on file paths:
  - `controllers.md`: `Controllers/`, `ViewComponents/`, `Program.cs`
  - `data.md`: `Data/`, `Entity/`, `Migrations/`
  - `views.md`: `Views/`, `wwwroot/`
  - `viewmodels.md`: `Models/`

  Each file separates "Current implementation" from "Standards", so existing defects are not copied as patterns.
- **`docs/technical-debt.md`:** known security and behavior defects, plus the naming-refactor backlog.

**Attribution.**
- AI contribution: Not recorded per file.
- Human decision: the developer set the rules themselves: approval gates, English identifiers with Turkish UI text, and one rename per commit.

**Verification.** None. These are documentation files with no build impact.

**Limitations.** The rules are instructions to the assistant, not enforced checks. Only the naming rules are machine-enforced (next entry).

---

## 2026-12-04: `.editorconfig` and Roslyn analyzer integration

**Change.**
- Added `.editorconfig` with formatting defaults (CRLF; spaces in `.cs` files; tabs in `.cshtml` files) and .NET naming rules matching `CLAUDE.md`:
  - PascalCase for types, methods, properties, events, namespaces and constants
  - an `I` prefix for interfaces
  - camelCase for parameters and locals
  - `_camelCase` for private fields
  - an `Async` suffix for async methods
- Set the `IDE1006` severity to `warning` and enabled `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>` in `BlogApp.csproj`, so naming violations show up in `dotnet build` and not only in the IDE.
- Two scoped exceptions:
  - In `Controllers/**.cs`, async methods only need PascalCase, because MVC strips the `Async` suffix from action names.
  - In `Migrations/**.cs`, `IDE1006` is off, because those files are scaffolded by `dotnet-ef`.

**Attribution.**
- AI contribution: wrote the `.editorconfig` and the project setting.
- Human decision: the naming standard itself (`CLAUDE.md`), and approval to commit.

**Verification.**
- `IDE1006` warnings went from 2 to 0 (before: reported by developer; after: verified at log update).
- Total warnings went from 3 to 1 (before: reported by developer; after: verified at log update).

**Limitations.** IDE1006 doesn't check enum members, spelling, language or word boundaries. For example, `_postrepository` passes as `_camelCase`. These need manual review, as noted in `docs/technical-debt.md`.

---

## 2026-12-04: Naming refactor and Bootstrap color mapping

**Change.** These renames preserve behavior:

- **Seeding:** the seed entry point is now `SeedData.SeedTestData` (called from `Program.cs`).
- **Fields:** repository fields in controllers and view components now use `_camelCase`.
- **Locals and parameters:** the `AddComment` parameters, plus the locals `existingUser` and `updatedPost`.
- **Views:** in `Views/Posts/Details.cshtml`, the JavaScript and DOM names of the comment script were renamed.
- **Imports file:** `Views/_Viewimports.cshtml` became `Views/_ViewImports.cshtml`, a case-only rename done in two `git mv` steps because `core.ignorecase` is `true`.
- **Tag colors:**
  - The enum `TagColors { primary, danger, warning, success, secondary, ınfo }` became `TagColor { Primary = 0, …, Info = 5 }`. The explicit int values keep the stored database values unchanged.
  - The new `Entity/TagColorExtensions.cs` adds `ToCssClassName()`, which maps each member to its lowercase Bootstrap class name.
  - This also fixed a defect: the old member `ınfo` (with a Turkish dotless `ı`) rendered the CSS class `ınfo`, which Bootstrap doesn't recognize.

**Attribution.**
- AI contribution: made the renames, added `TagColorExtensions`, and updated `docs/technical-debt.md`.
- Human decisions:
  - The developer defined the scope through the backlog and approval rules.
  - The developer's own earlier edits in the same files are not part of the AI work and are to be kept out of the refactor commits unless the developer says otherwise. These are the leading whitespace on line 1 of `Controllers/UsersController.cs` and the cleanup in `Data/Concrete/EfCore/EfPostRepository.cs`.

**Verification.**
- Build: 0 errors, 0 IDE1006 warnings (verified at log update).
- Database mapping: `dotnet ef migrations has-pending-model-changes` reports no changes, which confirms the enum rename didn't change the EF Core model (verified at log update).
- Runtime: the app was started with `dotnet run --launch-profile http`, and `GET /Posts` returned HTTP 200. The tag menu and the new-posts sidebar ran their queries without errors (verified 2026-12-04 by the assistant).
- Comment submission: the AJAX `AddComment` POST was tested manually and worked (reported by developer). The assistant didn't run this test, because it writes to the database.

**Limitations.**
- Not tested in this work: rendering of every tag color on the details page, and the post create/edit pages.
- Still in the backlog: async repository writes, and the optional `EditPost`/`PostCreateViewModel` renames (`docs/technical-debt.md`).

---

## 2026-12-04: Auto Memory configuration and cross-session persistence test

**Change.** Used Claude Code's Auto Memory to carry project knowledge between sessions. Memory notes live in the developer's local Claude Code profile, outside the repository, and are not version-controlled. Two notes were saved:

- **Build environment:**
  - The installed SDK is newer than the `net8.0` target.
  - `dotnet build` output is localized to Turkish, so diagnostics are parsed by their codes.
  - Git `core.ignorecase` is `true`, so case-only renames need two steps.
  - The read-only EF model check command.
- **Refactor status:** the work is uncommitted and awaiting approval, the planned commit split, and which hunks belong to the developer.

**Attribution.**
- AI contribution: wrote the memory notes during the refactor session.
- Human decision: the developer designed and ran the persistence test.

**Test and result (2026-12-04).**
- **Method:** in a new session, the developer asked the assistant to describe the build environment and Git behavior from memory, without inspecting the repository.
- **Result:** the assistant recalled the facts above from the memory notes.
- **Later checks the same day:**
  - The Turkish build output was confirmed: the summary lines are "Uyarı" and "Hata".
  - The EF check returned the recorded message.

**Limitations.**
- One recorded instruction was wrong. The note recommends `git add -p` to keep the developer's hunks out of commits, but interactive git commands aren't supported in the assistant's environment. The note was corrected to use non-interactive selective staging instead.
- Memory notes are a snapshot from when they were written. They are not a source of truth and must be re-checked against the repository before anyone acts on them.

---

## 2026-12-05: xUnit test project and the first unit tests

**Change.**
- Added `tests/BlogApp.Tests` (`net8.0`, xUnit v2, three packages) to `BlogApp.sln`. Recorded in ADR 0002.
- `BlogApp.csproj` now excludes `tests\**` from its globs.
- Added `Entity/TagColorExtensionsTests.cs`, 11 cases in Arrange–Act–Assert form:
  - every member maps to its lowercase Bootstrap theme name (a Theory over 6 values);
  - every defined member has a non-empty lowercase mapping (a guard for future members);
  - undefined values (-1, 6, `int.MaxValue`) return an empty string and don't throw;
  - `default(TagColor)` maps to `primary`.
- Logged a view-level gap in `docs/technical-debt.md`: a null `Tag.Color` renders empty `bg-`/`text-` classes.

**Attribution.**
- AI contribution: inspected the project, proposed the setup, wrote the test project, the tests and these docs.
- Human decision: the developer approved the plan, including the empty-string contract for undefined values.

**Verification (2026-12-05).**
- `dotnet build BlogApp.sln`: 0 errors and 0 warnings (the baseline was 0 warnings).
- `dotnet test`: 11 of 11 passed.
- Mutation check: changing the `Info` mapping to `"ınfo"` made exactly one case fail. The original file was restored from git.
- Exclusion check: with the `tests\**` exclusion removed, `dotnet build BlogApp.csproj` failed with 35 errors (CS0579, duplicate assembly attributes). The exclusion was restored.
- Not verified: no pages were run in the browser. The app's source files are unchanged; only the project file changed.

---

## 2026-12-07: Moq and the first UsersController unit tests

**Change.**
- Added `Moq` 4.20.72 to `tests/BlogApp.Tests`.
- Added `Controllers/UsersControllerTests.cs`, with 6 cases:
  - `Login` with invalid `ModelState`: returns the view with the same model, never reads `Users`, and doesn't sign in.
  - `Login` with valid input and no matching user: three email and password combinations, plus an empty repository. Returns the view with the model-level credentials error, reads `Users` once, and doesn't sign in or out.
  - `Register` with invalid `ModelState`: returns the view, and neither queries nor creates a user.
- No production code was changed. Findings were added to `docs/technical-debt.md`: a `Register` duplicate error that is lost on redirect, a misleading `Login` error text, synchronous queries, and the `Register` paths that can't be unit-tested.
- Updated `.claude/rules/tests.md`: Moq is installed, the controller test setup, and the `Async` suffix on async tests.

**Attribution.**
- AI contribution: inspected `UsersController` and `IUserRepository`, wrote the tests, and recorded the findings.
- Human decision: the developer chose the scenarios (invalid ModelState, and valid input with no matching user).

**Verification (2026-12-07).**
- `dotnet build`: 0 errors and 0 warnings. A first draft produced 4 IDE1006 warnings because the async test methods had no `Async` suffix; they were renamed.
- `dotnet test`: 17 of 17 passed (11 existing, 6 new).
- Mutation checks, made one at a time on `UsersController.cs` and restored byte for byte (the file holds uncommitted developer edits):
  - `&&` changed to `||` in the `Login` query: 2 tests failed.
  - `Login` `ModelState` check removed: 1 failed.
  - `Register` `ModelState` check removed: 1 failed.
- Not verified: the `Register` success and duplicate paths (they use `FirstOrDefaultAsync`), the `Login` success path, and the pages in a browser.

---

## 2026-12-10: Successful-login unit test for UsersController

**Change.**
- Added `Login_ValidCredentials_SignsInWithUserClaimsAndRedirectsToPostsIndexAsync`. The test checks:
  - the redirect to `Posts/Index`;
  - exactly one `SignInAsync` call with the cookie scheme;
  - the identity's authentication type;
  - the `NameIdentifier`, `Name`, `GivenName` and `UserData` claims, with no `Role` claim for a non-admin user;
  - `IsPersistent`.
- Fixed two problems in the test fixture:
  - The service-provider mock returned the `Mock<IAuthenticationService>` wrapper instead of `.Object`, which would break any sign-in or sign-out.
  - The fixture now sets `Url` to a mocked `IUrlHelper`, because `RedirectToAction` resolves `IUrlHelperFactory` otherwise.
- No production code was changed.

**Attribution.**
- AI contribution: wrote the test and the fixture fixes.
- Human decision: the developer asked for the scenario and the assertions (redirect, scheme, claims, `SignInAsync` through Moq) and ruled out production changes.

**Verification (2026-12-10).**
- `dotnet build`: 0 errors and 0 warnings.
- `dotnet test`: 18 of 18 passed. The first run failed with the missing `IUrlHelperFactory`; the fixture fix above resolved it.
- Not done: a mutation check, because the developer ruled out touching production code. The admin-role claim path is not tested, and no pages were run in a browser.

---

## 2026-12-14: Remaining Moq-testable UsersController paths

**Change.**
- Added 9 cases to `Controllers/UsersControllerTests.cs`:
  - `Login` (GET): an authenticated user is redirected to `Posts/Index`; an anonymous user gets the login view.
  - `Logout`: signs out once with the cookie scheme, never signs in, and redirects to `Users/Login`.
  - `Login` (POST): signs out before signing in, and the hardcoded admin email gets exactly one `Admin` role claim.
  - `Profile`: a null or empty user name returns 404 without reading `Users`; an unknown user name returns 404; an existing user name returns the view with that user.
- Added a `RecordAuthenticationCalls` helper to the fixture, which records the order of sign-out and sign-in calls.
- Removed 2 tests after a necessity review:
  - `Login_NoUsersRegistered_...`: it duplicated the unknown-email case of the no-match theory.
  - A `Register` (GET) test: that action has no logic to test.
- No production code was changed.

**Attribution.**
- AI contribution: mapped which `UsersController` paths had no tests, wrote the tests, and reviewed every test for redundancy.
- Human decision: the developer chose "tests only" (no production changes), picked which redundant tests to remove, and kept the sign-out order test, the `TagColor` default-value test and the extra theory cases.

**Verification (2026-12-14).**
- `dotnet build`: 0 errors and 0 warnings.
- `dotnet test`: 26 of 26 passed (17 existing, 9 new).
- Not done: mutation checks, because `UsersController.cs` holds uncommitted developer edits. Also not covered: the `Register` (POST) success and duplicate paths (they still need the EF test-provider ADR). No pages were run in a browser.

---

## 2026-12-14: PostsController unit tests

**Change.**
- Added `Controllers/PostsControllerTests.cs`, 12 cases covering the actions that work with Moq:
  - `AddComment`: creates the comment for the post and the user ID from the claim (a theory, including Turkish text), and returns the JSON payload the jQuery caller reads.
  - `Create` (POST): invalid input returns the view without saving; valid input creates an inactive post for the current user and redirects to `Index`; the form can't publish a post.
  - `Edit` (GET): a null or unknown ID returns 404; an existing ID returns the copied fields and all tags.
  - `Edit` (POST): invalid input returns the view with all tags without saving; valid input saves the copied post with the same `tagIds` and redirects to `List`; an empty tag selection is passed through.
- Not covered:
  - `Index`, `Details` and `List`, which need the EF test-provider ADR;
  - `Create` (GET), which has no logic;
  - `PublishedOn`, which comes from `DateTime.Now`;
  - known or undefined behavior: anonymous requests, empty comment text, and non-admins publishing through `Edit`.
- Logged 11 new findings in `docs/technical-debt.md`.
- No production code was changed.

**Attribution.**
- AI contribution: analyzed `PostsController`, wrote the test plan, the tests and the defect list.
- Human decision: the developer limited the work to unit tests (no integration tests, no production changes).

**Verification (2026-12-14).**
- `dotnet build --no-incremental`: 0 errors and 0 warnings.
- `dotnet test`: 38 of 38 passed (26 existing, 12 new).
- Mutation checks on `PostsController.cs` (no uncommitted edits), one at a time, restored with `git checkout`:
  - `Create` sets `IsActive = true`: 2 tests failed.
  - `Edit` (POST) `ModelState` check removed: 1 failed.
  - `AddComment` saves `PostId = 0`: 2 failed.
  - `Edit` (GET) gives the view an empty tag list: 1 failed.
- Not verified: no pages were run in a browser.

---

## 2026-12-14: PostsController test plan, step 1 (tests that need no ADR)

**Change.**
- Wrote a test plan for every `PostsController` action and implemented its first step. That step needs no production changes and no EF test-provider ADR.
- `Controllers/PostsControllerTests.cs`:
  - The JSON test now serializes with `JsonSerializerDefaults.Web`, the casing MVC sends, and asserts `publishedOn`. The old version used PascalCase, which the jQuery caller never sees.
  - `Edit_UnknownId_ReturnsNotFound` became a theory over `0`, `-1` and `99`.
  - New: `Edit` (GET) for a post without tags; `Edit` (POST) for an admin who publishes or unpublishes (a theory over `IsActive`).
  - New: two reflection theories on action attributes. `[Authorize]` (any role, no `[AllowAnonymous]`) on `Create` (GET), `List` and `Edit` (POST); `POST` only on `AddComment`, `Create` (POST) and `Edit` (POST).
- New `Models/PostCreateViewModelTests.cs`: a valid model has no errors; a missing or blank `Title`, `Description`, `Content` or `Url` gives exactly one error for that field.
- Logged new findings in `docs/technical-debt.md`:
  - a non-admin edit unpublishes the post;
  - the new comment is appended unescaped (self-XSS);
  - the comment counter loses its label;
  - `Url` format isn't validated;
  - `Edit` (GET) queries synchronously;
  - minor view and script issues.
- Not covered on purpose:
  - known defects: the missing `[Authorize]` attributes, a non-admin's `IsActive`, and `AddComment` input validation;
  - `Index`, `Details` and `List`, which need the EF test-provider ADR.

  Each defect's test is to be added together with its fix.
- No production code was changed.

**Attribution.**
- AI contribution: analyzed the controller, views and existing tests, wrote the plan, the tests and the defect list.
- Human decision: the developer asked for a plan first and then approved implementing it, still without production changes.

**Verification (2026-12-14).**
- `dotnet build --no-incremental`: 0 errors and 0 warnings.
- `dotnet test`: 59 of 59 passed (38 existing, 21 new cases).
- Mutation checks, one at a time, each restored with `git checkout`:
  - `[Authorize]` removed from `List`: 1 test failed.
  - `[HttpPost]` removed from `AddComment`: 1 failed.
  - the admin's `IsActive` forced to `true`: 1 failed.
  - `Edit` (GET) gives only the post's own tags to `ViewBag.Tags`: 2 failed.
  - `Edit` (GET) returns 404 only for positive IDs: 2 failed.
  - `[Required]` removed from `Url`: 2 failed.
- Not verified:
  - there's no production mutation for the JSON casing fix, because the casing comes from MVC's defaults, not from the controller;
  - no pages were run in a browser.

---

## 2026-12-14: PostsController security fixes (plan step 1 of 4)

**Change.**
- `PostsController`:
  - `[Authorize]` added to `Create` (POST), `AddComment` and `Edit` (GET). Every action that creates or changes data, or shows a form for it, now requires sign-in. `Index` and `Details` stay public.
  - `Edit` (POST) loads the stored post first and returns `NotFound()` when it doesn't exist. Only an admin's form value for `IsActive` is used; anyone else keeps the stored value. The dead `Admin` branch is gone.
- `PostsControllerTests`:
  - Three `Edit` (POST) tests now set up the stored post, which is the new precondition. Without it they got `NotFound` (4 failures before the update).
  - The admin theory now starts from the opposite stored value.
  - New: a non-admin keeps the stored `IsActive` in both directions; an unknown post ID returns 404 without saving; the `[Authorize]` theory covers the three newly protected actions.
- `docs/technical-debt.md`: removed the fixed items, narrowed the ownership item, and added two notes:
  - `Edit` (POST) now loads the post twice (controller and repository);
  - the comment AJAX call has no `error` handler for an expired session.
- Not in this step: post ownership checks, which remain in the technical-debt register.

**Attribution.**
- AI contribution: implemented the fixes, updated and added the tests, ran the checks.
- Human decision: the developer chose to work through the remaining plan in order, starting with these security fixes.

**Verification (2026-12-14).**
- `dotnet build --no-incremental`: 0 errors and 0 warnings. `dotnet test`: 65 of 65 passed (59 before, 6 new cases).
- Mutation checks on `PostsController.cs`, one at a time, restored from a byte-for-byte copy (the fix was uncommitted):
  - `IsActive` from the form for everyone: 2 tests failed.
  - Nobody counts as admin: 3 failed.
  - No 404 for an unknown post: 1 failed.
  - `[Authorize]` removed from `AddComment`, `Edit` (GET) or `Create` (POST): 1 failed each.
- Manual checks against the local app (LocalDB):
  - Anonymous: `/posts` and `/posts/details/PHP` return 200. `GET` `/posts/edit/2`, `/posts/create` and `/posts/list`, and `POST` `/posts/AddComment`, `/posts/create` and `/posts/edit` redirect (302) to `/Users/Login`.
  - As the seeded non-admin:
    - The edit form has no `IsActive` field.
    - Re-saving the published post 4 kept it published.
    - Re-saving the unpublished post 2 with a crafted `IsActive=true` kept it unpublished.
    - The form fields were identical before and after both saves.
    - An edit for post ID 9999 returned 404.
  - A first manual run was discarded: `dotnet run --no-build` started a binary left over from the last mutation. The app was rebuilt and the tests run again before the checks above.
- Not verified: the comment form in a real browser. Post 2 ("PHP 2") was already unpublished before this work, probably by an earlier non-admin edit (the old defect).

---

## 2026-12-15: ADR 0003, SQLite in-memory for EF Core-backed tests (plan step 2 of 4)

**Change.**
- ADR 0003 (accepted): database-backed tests use SQLite in-memory through EF Core.
  - `Microsoft.EntityFrameworkCore.Sqlite` 8.0.0 was added to the test project only, matching the app's EF Core version.
  - The ADR records the main trade-off: SQLite compares text case-sensitively, while the app's LocalDB collation (`SQL_Latin1_General_CP1_CI_AS`, read with `sqlcmd`) doesn't.
- New `TestSupport/TestDatabase.cs`: one in-memory database per test, with `Seed` to arrange and `CreateContext()` to act.
- New `Controllers/PostsControllerDatabaseTests.cs`, 10 cases, using the real EF repositories:
  - `Index`: no tag, or an empty tag, returns only active posts; a tag (including `web-tasarım`) returns only active posts with that tag; an unknown tag returns nothing.
  - `Details`: an existing URL returns that post; the author, tags and comment authors are loaded.
  - `List`: a regular user gets only their own posts, including inactive ones; an admin gets every post.
- New `Data/Concrete/EfCore/EfPostRepositoryTests.cs`, 5 cases for `EditPost`:
  - it saves the editable fields;
  - it keeps the author, image and publish date;
  - it replaces the tags with exactly the given IDs;
  - with no tag IDs it removes every tag from the post, but the tags themselves stay;
  - an unknown ID changes nothing.
- Updated `.claude/rules/tests.md` (provider, naming, database test rules), `docs/technical-debt.md` (the items that waited for this decision) and the `PostsControllerTests` header.
- Not covered on purpose: the `Details` 404 and unpublished cases (known defects, step 3), and the `Register` paths (now possible, not yet written).
- No production code was changed.

**Attribution.**
- AI contribution: drafted the ADR with the alternatives, wrote the helper and the tests, ran the checks.
- Human decision: the developer approved ADR 0003 and chose to stack this work on `fix/posts-authorization`.

**Verification (2026-12-15).**
- `dotnet build --no-incremental`: 0 errors and 0 warnings. A first build had one CS8620 nullability warning in a test tuple; it was fixed.
- `dotnet test`: 80 of 80 passed on `fix/posts-authorization` (65 existing, 15 new). It was also run on `master`, where 53 of 53 passed.
- Mutation checks, one at a time, restored with `git checkout`:
  - `Index` without the `IsActive` filter: 4 tests failed.
  - `Index` tag filter inverted: 3 failed.
  - `Details` without `ThenInclude(User)`: 1 failed.
  - `Details` without `Include(Tags)`: 1 failed.
  - `List` shows everything to regular users: 1 failed.
  - `List` filters admins too: 1 failed.
  - `EditPost` doesn't replace tags: 2 failed.
  - `EditPost` doesn't save `IsActive`: 1 failed.

  The two `Include` failures confirm that separate contexts for arranging and acting really test the loading.
- Not verified: no pages were run, because no production code changed.

---

## 2026-12-15: Details returns 404 for unknown and unpublished posts (plan step 3 of 4)

**Change.**
- `PostsController.Details`: a null or empty URL returns `NotFound()` without querying. An unknown URL or an unpublished post returns `NotFound()` for every user. Before, it returned `View(null)` (a 500 in the view), and unpublished posts were public.
- `NewPosts` (sidebar): lists only published posts. The filter comes before `Take(5)`, so an unpublished post doesn't take a place.
- Tests:
  - `PostsControllerDatabaseTests`: unknown URL; unpublished post, anonymous and as admin.
  - `PostsControllerTests`: a null or empty URL returns 404 without reading `Posts`.
  - New `ViewComponents/NewPostsTests` (database-backed): only published posts; the five newest published posts, newest first.
- `docs/technical-debt.md`: removed the three fixed items. `.claude/rules/tests.md`: lists the new test file.

**Attribution.**
- AI contribution: implemented the fix and the tests, found that the sidebar would otherwise link to 404 pages, ran the checks.
- Human decision: the developer chose 404 for every user (no preview for authors or admins) and to include the sidebar in this step.

**Verification (2026-12-15).**
- `dotnet build --no-incremental`: 0 errors and 0 warnings. A first build failed on a missing `using` in the new test file (`IViewComponentResult`); it was fixed.
- `dotnet test`: 87 of 87 passed (80 existing, 7 new cases).
- Mutation checks, one at a time, restored from byte-for-byte copies (the fix was uncommitted):
  - `Details` shows unpublished posts: 2 tests failed.
  - No 404 when no post is found: 3 failed.
  - No empty-URL guard: 2 failed.
  - `NewPosts` without the filter: 2 failed.
  - `NewPosts` filtering after `Take(5)`: 1 failed.
- Manual check against the local app after a clean rebuild:
  - the sidebar and the `Index` list show the same 5 published posts, so `tinymce-docs` dropped out of the sidebar;
  - `/posts/details/Angular` and `/posts/details/aspnet-core` return 200;
  - `/posts/details/PHP` and `/posts/details/tinymce-docs` (unpublished), an unknown URL and an empty URL return 404.
- Not verified: the 404 page's appearance (the app has no custom error page; see the `HomeController` item).

---

## Commit status

- **How it was committed:**
  - With developer approval, the work from 2026-12-04 was committed as separate Conventional Commits: build configuration, one commit per rename, and documentation.
  - Selective staging was used, and existing history was not rewritten.
  - It was not pushed.
- **Excluded from those commits:** the developer's own uncommitted edits in `Controllers/UsersController.cs` (line 1) and `Data/Concrete/EfCore/EfPostRepository.cs`. They stay in the working tree.
- **Not done in this work:** no automated tests exist, and none were added. Verification relies on the build, the EF model check and the manual checks listed above.
