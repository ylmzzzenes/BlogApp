---
paths:
  - "Views/**/*.cshtml"
  - "wwwroot/**"
---

# Views and front end

## Current implementation
- `Views/Shared/_Layout.cshtml` loads Bootstrap 5.3 and Bootstrap Icons from CDNs, then `wwwroot/css/style.css` and `site.css`. jQuery and TinyMCE are loaded in individual views. The `wwwroot/lib` (libman) copies are unused.
- The sidebar view components are rendered with `<vc:tags-menu>` and `<vc:new-posts>` (enabled by `@addTagHelper *, BlogApp` in `_ViewImports.cshtml`).
- `Posts/Details` renders `Post.Content` with `@Html.Raw`. Its comment form posts with `$.ajax` and appends the JSON result.
- Images are file names under `wwwroot/img`, about 1.3 MB of JPEGs.

## Design standards (modern, minimal, consistent)
- **Typography**:
  - Use Bootstrap's type scale only: `h1`–`h6`/`.display-*` for headings, `.lead` for intros, `.small` and `.text-body-secondary` for metadata.
  - Use one `h1` per page and don't skip heading levels.
- **Spacing**:
  - Use Bootstrap spacing utilities (`m*-`/`p*-`/`gap-` 1–5) instead of custom pixel values.
  - Use consistent vertical rhythm: one spacing step between related items and a larger step between sections.
- **Color**:
  - Use Bootstrap theme colors and CSS variables only. Keep one primary accent, and use contextual colors only for meaning (success, danger, etc.).
  - No hard-coded hex values in views.
  - Keep WCAG AA contrast (4.5:1 for body text).
- **Hierarchy**:
  - Give each page one clear primary action (`btn-primary`). Secondary actions use outline or link buttons.
  - Show post metadata (author, date, tags) consistently in the same order and style.
- **Layout**:
  - Design mobile first with the Bootstrap grid. Pages must work from 360 px wide without horizontal scrolling.
  - Reuse layout patterns and partials instead of copying markup.
- **Interaction**:
  - Every interactive element is a real `<a>` or `<button>` with a visible focus state.
  - Show validation messages next to fields.
  - Show loading and disabled states for AJAX actions, and give feedback on success or failure.

## Accessibility
- Inputs have associated `<label>`s (`asp-for`). Icons-only controls need `aria-label`. Decorative icons get `aria-hidden="true"`.
- Images have meaningful `alt` text, or `alt=""` if decorative.
- Use semantic landmarks (`header`, `nav`, `main`, `footer`) and make sure keyboard navigation works.

## Security
- Prefer Razor encoding. Only use `Html.Raw` on content sanitized on the server.
- Forms use tag helpers so antiforgery tokens are emitted. AJAX requests include the token.

## Performance
- Images:
  - Set `width`/`height` and `loading="lazy"` below the fold.
  - Use resized, compressed images (WebP where possible).
  - Don't serve originals larger than they are displayed.
- Dependencies:
  - Add no new front-end libraries without approval.
  - Load scripts at the end of the body or with `defer`, and only on the pages that use them (`@section Scripts`).
  - Pin CDN versions.
- Measure, don't assume:
  - Record before and after numbers (Lighthouse or DevTools: LCP, CLS, transfer size) for any performance claim, with the tool and conditions used.
  - If you didn't measure, say so.
