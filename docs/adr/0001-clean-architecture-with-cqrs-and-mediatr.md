# ADR 0001: Clean Architecture with CQRS and MediatR

- **Status:** Accepted (retroactive)
- **Date:** 2026-06-22 (first commit, "Create solution architecture"; the decision itself is not dated)
- **Deciders:** Repository owner (inferred; deciders not recorded)

> Written after the fact from the repository contents; the original discussion is not recorded.

## Context

SportsClubEventManager is a Master's thesis prototype that digitises event registration for a sport shooting club (see the README). It grew through several iterations: read-only API, self-registration, Blazor UI, authentication and roles, admin panel, CSV import, metrics, n8n notifications and CI/CD.

The very first commit already creates the solution with the layered structure (`Domain`, `Application`, `Infrastructure`, `Api`, `Web`, plus `Shared`). The README says the project was started from the author's own solution template, [BlitzSliceForge](https://github.com/AlejBlasco/BlitzSliceForge), "a .NET solution template in Clean Architecture". `docs/architecture/architecture.md` describes the result and the patterns in use.

## Constraints

Only constraints that the repository evidences are listed.

- Single author, academic context, with a TFM (Master's thesis) deliverable. Team size is not stated anywhere, but the commit history and the "personal projects" section of the README point to one person.
- The project must stay testable at several levels: the test projects under `tests/` reference xUnit, NSubstitute, bUnit, Testcontainers (`Testcontainers.MsSql`), WireMock.Net, Respawn and `Microsoft.AspNetCore.Mvc.Testing`.
- Stack is .NET 10 with EF Core on SQL Server, ASP.NET Core Web API and Blazor Server.
- The dependency rule is stated in `docs/architecture/architecture.md` (section 1) and materialised by the `ProjectReference` entries in the `.csproj` files (section 3): `Domain` references no other project and `Application` references only `Domain` and `Shared`. Whether it was ever a hard requirement is not recorded.

## Options considered

The repository does not record any alternatives that were weighed when this was chosen. The options below are **considered now**, not then.

### Option A: Clean Architecture, CQRS via MediatR, vertical slices in `Application` (chosen)

- **Pros:** domain isolated from EF Core and ASP.NET Core; each use case is one folder (command, handler, validator); cross-cutting logging and validation sit in a MediatR pipeline; `Application` depends only on interfaces such as `IApplicationDbContext`, which keeps handlers unit-testable.
- **Cons:** more projects and ceremony than the feature set strictly needs; one request/handler/validator triple per use case; MediatR adds an indirection that makes call paths harder to follow in a debugger.

### Option B: Single ASP.NET Core project with services and EF Core directly (considered now)

- **Pros:** far less ceremony; fewer files; quick for a prototype.
- **Cons:** business rules (capacity, duplicate registration) would sit next to persistence and HTTP code; harder to test without a database; weaker story for the thesis, whose subject includes architecture and patterns.

### Option C: Layered architecture with explicit repositories and application services (considered now)

- **Pros:** familiar, no MediatR dependency.
- **Cons:** `architecture.md` states that an explicit repository layer was deliberately avoided because `DbSet<T>` already is one; service classes tend to grow into large classes holding many use cases.

## Decision

We use Clean Architecture with the dependency rule enforced by project references, CQRS through MediatR with `LoggingBehavior` and `ValidationBehavior` in the pipeline, and `Application` organised by feature (vertical slices).

## Rationale

What the repository records (`docs/architecture/architecture.md`, sections 1, 5, 6, 8 and 14):

- Isolate the business domain from technical details, so that dependencies point inward only.
- Separate read intent from write intent, and keep each use case self-contained.
- Decouple controllers from handlers with a mediator and apply cross-cutting behaviour (logging, validation) without touching each use case.
- Expose `DbSet<T>` through `IApplicationDbContext` instead of writing a repository layer, to avoid an indirection that "would add no value here".

What the repository does **not** record: why Clean Architecture was preferred over a simpler structure for a prototype of this size, whether the thesis requirements pushed towards it, and why MediatR was picked over hand-written handlers. Reasoning not recorded.

## Consequences

### Positive

- `Domain` has no `ProjectReference` to any other project (verified in `architecture.md`, section 3).
- Handlers are small and can be unit-tested against `IApplicationDbContext`.
- Adding a use case follows a fixed shape, which suited the milestone and issue based delivery recorded in the README.
- Infrastructure details (n8n notifications, Prometheus metrics) were added behind interfaces (`IWorkflowNotifier`, `IApplicationMetrics`) without touching handlers' structure.

### Negative

- For a prototype of this size the number of projects and files is high.
- MediatR is a third-party dependency that sits in the core call path. The `Application`, `Api` and `Infrastructure` projects pin it to `[12.5.0, 13.0.0)`.
- Exceptions thrown from handlers are mapped partly in controllers (`try/catch`) and partly in `ExceptionHandlingMiddleware`, a split the architecture doc describes as it is (section 10).

## Risks

| Risk | Likelihood | Impact | Mitigation or early signal |
|---|---|---|---|
| The pin to MediatR 12.x blocks future upgrades, or the library stops being maintained on that line | Not assessed in the repository | Medium | The version range is pinned deliberately (reason not recorded); watch the dependabot PRs configured in `.github/dependabot.yml` |
| Ceremony slows small changes | Medium (inferred) | Low | Keep one folder per use case; do not add layers beyond the existing ones |

## Principles applied

- [P6. Design for change where change is expensive](https://github.com/AlejBlasco/tech-lead-playbook/blob/master/docs/principles.md): persistence and external providers (n8n, Prometheus metrics, password hashing, token service) sit behind interfaces defined in `Application`.
- [P1. Simplicity over complexity](https://github.com/AlejBlasco/tech-lead-playbook/blob/master/docs/principles.md): set partly aside here. The structure is heavier than the feature set strictly requires, and the repository does not record why that was accepted.

## Revisit triggers

- MediatR stops being maintained on the pinned 12.x line, or the pin has to be lifted for another reason.
- A handler needs to call another handler through `IMediator` more than occasionally, which would signal that slices are not independent.
- The project is continued beyond the thesis by more than one person and the ceremony becomes a recorded source of friction.
