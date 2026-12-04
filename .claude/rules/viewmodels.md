---
paths:
  - "Models/**/*.cs"
---

# View models

## Current implementation
- `Models/` holds form and page view models: `LoginViewModel`, `RegisterViewModel`, `PostCreateViewModel` (used by both Create and Edit), and `PostsViewModel`.
- Validation uses data annotations with Turkish `Display` names and error messages.

## Standards
- Views and forms bind to view models, never directly to entities. Map in the controller.
- Expose only the fields the form needs. Server-controlled values (`UserId`, `IsActive` for non-admins, dates) must not be bindable inputs.
- Validate with data annotations (`Required`, `StringLength`, `EmailAddress`, `Compare`) and keep messages in Turkish. Identifiers stay in English.
- Property names are form field names. Renaming one requires updating its views, `asp-for` usages and any JS that posts it.
- Split a shared view model only when Create and Edit really diverge. Don't add base classes or mapping libraries pre-emptively.
