# ADR-0002: Monorepo layout

- **Status:** Accepted
- **Date:** 2026-12-01

## Context

Five services, a gateway, a shared kernel, a React app and the infrastructure definitions must
live somewhere. They are maintained by one team and change together frequently during early
development.

## Decision

One Git repository containing `backend/` (including `backend/infrastructure/` and the
`frontend/` pnpm workspace) with a single solution file at `backend/Locora.sln`.

Services remain **logically independent** even though they are physically co-located: each has
its own project set, database, configuration and Dockerfile, and could be lifted into its own
repository without changing a line of code.

## Consequences

**Positive**
- One clone, one `docker compose up`, one build command.
- Cross-cutting changes — a package bump, a SharedKernel contract change — are atomic in a
  single commit and a single CI run.
- Architectural rules are visible in one place and enforceable in one build.
- Discovering the system requires no repository hopping.

**Negative**
- CI must be selective or everything rebuilds on any change.
- Repository-level tooling (analyzers, editorconfig) applies uniformly, which occasionally
  forces compromise between projects.
- Access control is coarse — you cannot grant a contributor read access to one service only.

## Guardrails that keep independence real

- `Directory.Packages.props` centralises **versions**, not behaviour.
- `Locora.SharedKernel` contains only technical contracts; no service references it for
  business types.
- No project references cross service boundaries — accidentally coupling two services breaks
  the build.
- Each service has its own Dockerfile with its own build context, so image builds are already
  repository-independent.

## Alternatives considered

| Option | Why not |
|---|---|
| Repository per service | Correct once each service has its own team and release pipeline; overhead while they share a single team and change together, and it hides the architecture from anyone reading the code |
| Monorepo with a shared build orchestration tool | Adds a build system to learn before a single feature exists |
