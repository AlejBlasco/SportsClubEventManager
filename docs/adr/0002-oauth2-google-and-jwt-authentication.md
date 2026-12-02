# ADR 0002: Google OAuth2 and local credentials, with JWT access tokens and rotating refresh tokens

- **Status:** Accepted (retroactive)
- **Date:** 2026-06-30 (date of the technical design for issue #27)
- **Deciders:** Repository owner (inferred; deciders not recorded)

> Written after the fact from the repository contents; the original discussion is not recorded.

## Context

Members of the club register themselves for events, and administrators manage events, users and registrations. The application therefore needs to identify users and tell two roles apart (`User` and `Administrator`). The README lists "login with Google OAuth2 or email/password, JWT, and two roles" as iteration 4 of the project.

The design for issue #27 (`docs/technical/issue-27-oauth2-authentication.md`) is the main source for this ADR and contains a "Design decisions" section with alternatives that were recorded at the time. Later fixes are documented in the same file (issue #125, a hand-off between Api and Web for Google login) and in `docs/technical/issue-38-secrets-management.md`.

Architecture in play: the Blazor Server `Web` host calls the `Api` host over HTTP with a typed `HttpClient`. The Blazor code runs on the server, so the browser never calls the Api directly.

## Constraints

- Two hosts (`Api`, `Web`) that must share one identity. Credentials from the browser go to `Web` only.
- Users are club members, not necessarily with a Google account, hence local email and password in addition to Google (the reasoning for supporting both is not recorded; the code supports both).
- Single-person project, so no separate identity provider is operated. Secrets are supplied by configuration (issue #38).
- Prototype for a thesis, deployed to a personal homelab (see ADR 0003 and `docs/deployment/homelab-deployment.md`).

## Options considered

Alternatives below that are marked **recorded** come from the issue #27 design, which was written when the feature was built. Others are **considered now**.

### Option A: Google OAuth2 plus local credentials, JWT access token, rotating refresh token (chosen)

- **Pros:** no external identity infrastructure to run; short-lived access token limits exposure; refresh rotation limits the value of a stolen refresh token; local login keeps members without Google able to use the app.
- **Cons:** the application stores password hashes and refresh-token hashes and owns the whole token lifecycle; JWT signing key is a shared secret that must be protected; two code paths (local and Google) to keep consistent.

### Option B: Single long-lived token, no refresh (recorded, rejected)

- **Pros:** simplest.
- **Cons:** the design doc says larger exposure if captured.

### Option C: Access token only, re-authenticate on expiry (recorded, rejected)

- **Pros:** no refresh-token storage.
- **Cons:** the design doc says poor user experience.

### Option D: Self-hosted identity provider such as Keycloak or ASP.NET Core Identity UI (considered now)

- **Pros:** mature flows, MFA and account management out of the box.
- **Cons:** another component to run on the homelab, or a heavier framework than the thesis scope needs. Nothing in the repository says this was evaluated.

## Decision

We authenticate users with Google OAuth2 or local email and password. The Api issues a signed JWT access token (30 minutes) and an opaque refresh token (7 days, stored hashed, rotated on every refresh, revoked on logout). The Web host keeps its own cookie session (`.SportsClubEventManager.Auth`) and forwards the access token to the Api in an `Authorization: Bearer` header.

## Rationale

Recorded in the issue #27 design and visible in code:

- Short access token plus rotating refresh token: limited exposure of a captured token and acceptable user experience. Configured in `JwtSettingsOptions` (`AccessTokenExpirationMinutes = 30`, `RefreshTokenExpirationDays = 7`).
- `ClockSkew = TimeSpan.Zero` in the JWT bearer setup (`Api/Program.cs`).
- Passwords hashed with BCrypt (`PasswordHasher`); the design doc records Argon2id as "considered" and BCrypt as sufficient and simpler.
- Auto-creating a user on first Google sign-in; the doc records admin approval and email invitation as rejected because of user experience and complexity.
- Tokens are never stored in `localStorage` or `sessionStorage`; the doc records XSS exposure as the reason.
- Google login ends with a one-time exchange code rather than putting tokens in a URL or in Api cookies (issue #125 fix, same file).

Not recorded: why Google was the only external provider, why JWT with a symmetric HS256 key rather than asymmetric signing, and why local credentials are supported at all. Reasoning not recorded.

## Consequences

### Positive

- No separate identity service to deploy or monitor.
- Role claims travel in the token, so the Api can authorise without a database call per request (inference from the JWT design; not stated in the docs).
- The auth flow is covered by `docs/operations/autenticacion.md` for end users and by the technical doc for developers.

### Negative

- The project owns password storage, token rotation and revocation logic, which is security-sensitive code.
- The design doc itself is partly out of step with later behaviour: it describes `HttpOnly` cookies `access_token`/`refresh_token` as storage, while a later section of the same file states that the Web host never receives those Api cookies and builds its own session cookie. A reader needs the later section.
- Revocation of an access token before expiry is not possible; only the refresh token is revoked on logout.

## Risks

| Risk | Likelihood | Impact | Mitigation or early signal |
|---|---|---|---|
| JWT signing secret leaks or is weak | Low to medium (not assessed in the repo) | High | `JwtSettingsOptions` requires at least 32 characters; secrets are supplied via configuration and a secrets mechanism (issue #38) |
| Refresh token theft | Low | High | Rotation on refresh and hashing at rest (design doc) |
| Local and Google flows diverge | Medium (inferred) | Medium | The Web host builds claims in one place (`AuthenticationClaimsFactory`, per the issue #27 doc) |

## Principles applied

- [P4. Quality is shared](https://github.com/AlejBlasco/tech-lead-playbook/blob/main/docs/principles.md): security choices were written down with rejected alternatives next to the implementation.
- [P1. Simplicity over complexity](https://github.com/AlejBlasco/tech-lead-playbook/blob/main/docs/principles.md): BCrypt chosen over Argon2id explicitly because it is simpler and sufficient.

## Revisit triggers

- A second client (mobile app, third-party integration) needs tokens, which would justify asymmetric signing or a dedicated identity provider.
- The user base needs MFA, password reset by email or social providers other than Google.
- The signing secret has to be rotated and the current setup cannot do it without logging everyone out.
- A security review (the SDLC gate defined in `CLAUDE.md`) records findings against the token or cookie design.
