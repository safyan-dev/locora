# ADR-0007: Code quality enforced by the build

- **Status:** Accepted
- **Date:** 2026-12-01

## Context

Quality rules that rely on review are applied inconsistently and are discovered late. With 22
projects and five future contributors' worth of surface area, conventions stated in a README
decay; conventions enforced by the compiler do not.

Retrofitting analyzers onto a codebase that already has hundreds of warnings is painful and is
usually deferred forever. It is far cheaper to start strict and suppress deliberately.

## Decision

Make the build the enforcement point, from the first commit.

### Backend

`backend/Directory.Build.props` applies to all 22 projects:

```xml
<TreatWarningsAsErrors>true</TreatWarningsAsErrors>
<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
<EnableNETAnalyzers>true</EnableNETAnalyzers>
<AnalysisLevel>latest-recommended</AnalysisLevel>
<Nullable>enable</Nullable>
<Deterministic>true</Deterministic>
```

- **`TreatWarningsAsErrors`** — a warning is a build failure. Nothing accumulates silently.
- **`AnalysisLevel=latest-recommended`** — enables the CAxxxx quality rules beyond the SDK
  default, so issues like disposing leaks and culture-sensitive formatting fail early.
- **`EnforceCodeStyleInBuild`** — formatting and style rules participate in the build, not
  just in the IDE.
- **`GenerateDocumentationFile` + `CS1591` suppressed** — the XML documentation pipeline is
  available for Swagger without forcing a comment on every member.

### Central package management

`backend/Directory.Packages.props` is the only place a version appears. `PackageReference`
entries in project files carry **no `Version` attribute**, so bumping a package is one edit
rather than 22, and version drift between services is impossible.

### `.editorconfig` as the style contract

Repository-root configuration covering namespaces (file-scoped, folder-matching), `var` usage,
braces, `this.` qualification, and naming rules for interfaces, private fields, constants and
async methods. Analyzer severities are set per rule, so the contract and the build agree.

### Frontend

- `strict: true` plus `noUncheckedIndexedAccess` and `exactOptionalPropertyTypes` — the
  settings that actually catch bugs, not just the default strict bundle.
- ESLint with `typescript-eslint`'s type-checked rules and `--max-warnings 0`.
- Prettier for formatting, with ESLint's formatting rules disabled to avoid conflicts.

### The Docker consequence

`.editorconfig` is copied into every Docker build context. Without it the container build
compiles with different analyzer settings than the local build — the first containerized build
of this codebase failed exactly this way. **Any file that influences compilation must be in
the Docker context.**

## Consequences

**Positive**
- Convention violations are caught in seconds locally, not in review.
- The rules are visible, versioned and reviewable in one place.
- Suppressions are explicit — a `dotnet_diagnostic.X.severity = none` line carries its reason
  in a comment, so every exception from the standard is a recorded decision.
- New projects inherit everything by existing under `backend/`.

**Negative**
- Occasionally blocks work on a warning that does not matter. The fix is a documented
  suppression, not lowering the bar globally.
- A NuGet advisory on a transitive package fails the build. That is usually correct, but it
  means a blocked upgrade can require a pin.
- Analyzer updates can surface new failures on upgrade — intentional, but it makes package
  bumps real work.

## How to suppress a rule

```ini
# .editorconfig — with the reason, always
# Deliberate: the Result/Error pattern is fixed by the architecture.
dotnet_diagnostic.CA1716.severity = none
```

Suppress at the narrowest scope that works: a `#pragma warning disable` for one method beats a
project-wide `.editorconfig` entry, which beats lowering `AnalysisLevel`.

## Rules deliberately relaxed in this codebase

| Rule | Reason |
|---|---|
| `CA1710` | `ApplicationExceptionBase` is named for the layer it abstracts, not its base type |
| `CA1711` | `IIntegrationEventHandler` reads better than the suggested alternatives |
| `CA1716` | `Error` is the correct name for the Result pattern; it is not a C# keyword |
| `CA1303`, `CA1848`, `CA2007`, `CA1812`, `CA1852`, `CA1822`, `CA1515` | Localization, logging source-generation and async-context rules that would add noise without value before there is code to optimize |
| `IDE0058`, `IDE0032` | Fluent DI registration discards return values by design; `Result<T>.Value` needs custom logic |

## Alternatives considered

| Option | Why not |
|---|---|
| Rely on review and IDE hints | Inconsistent, late, and invisible to CI |
| `TreatWarningsAsErrors` added later | Retrofit means fixing hundreds of warnings at once and creates pressure to suppress them wholesale |
| StyleCop + analyzers | StyleCop overlaps almost entirely with `latest-recommended` plus editorconfig; the extra package earns little |
| A custom analyzer package | Real value at large scale, but premature before there are rules specific to this codebase |
