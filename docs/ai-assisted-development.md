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

## Commit status

- **How it was committed:**
  - With developer approval, the work from 2026-12-04 was committed as separate Conventional Commits: build configuration, one commit per rename, and documentation.
  - Selective staging was used, and existing history was not rewritten.
  - It was not pushed.
- **Excluded from those commits:** the developer's own uncommitted edits in `Controllers/UsersController.cs` (line 1) and `Data/Concrete/EfCore/EfPostRepository.cs`. They stay in the working tree.
- **Not done in this work:** no automated tests exist, and none were added. Verification relies on the build, the EF model check and the manual checks listed above.
