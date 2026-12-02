# Architecture Decision Records

This folder records the significant technical decisions of SportsClubEventManager: the situation, the options, what was chosen and why. The format and the criteria for writing one follow the [playbook's ADR guide](https://github.com/AlejBlasco/tech-lead-playbook/blob/master/docs/adr/README.md). New ADRs start from [`template.md`](template.md).

The first three ADRs were **written retroactively** from the repository contents (code, configuration, `docs/` and git history). The original discussions are not recorded. Where the reasoning is missing, the ADR says "reasoning not recorded" instead of inventing it, and options labelled "considered now" were not weighed at the time.

Note: the rest of the documentation in this repository is in Spanish; ADRs are written in English.

## Index

| ADR | Title | Status |
|---|---|---|
| [0001](0001-clean-architecture-with-cqrs-and-mediatr.md) | Clean Architecture with CQRS and MediatR | Accepted (retroactive) |
| [0002](0002-oauth2-google-and-jwt-authentication.md) | Google OAuth2 and local credentials, with JWT access tokens and rotating refresh tokens | Accepted (retroactive) |
| [0003](0003-reuse-existing-homelab-monitoring-stack.md) | Reuse the homelab's existing Prometheus and Grafana instead of shipping our own in production | Accepted (retroactive) |
