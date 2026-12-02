# ADR 0003: Reuse the homelab's existing Prometheus and Grafana instead of shipping our own in production

- **Status:** Accepted (retroactive)
- **Date:** 2026-07-12 to 2026-07-13 (design corrections recorded for issue #43; the final guide is dated 2026-07-14)
- **Deciders:** Repository owner (inferred; deciders not recorded)

> Written after the fact from the repository contents; the original discussion is not recorded.

## Context

The application exposes Prometheus metrics at `/metrics` on both `Api` and `Web` (issue #42, `prometheus-net`, with custom business metrics through `IApplicationMetrics`). Issue #43 asked for a Grafana dashboard. The development `docker-compose.yml` includes Prometheus, Grafana, node-exporter and cAdvisor. The production deployment runs on a personal homelab with Docker Compose and Portainer (`docs/deployment/homelab-deployment.md`).

`docs/observability/observability.md` states that the most important design decision of this work is that the project does **not** deploy its own Prometheus or Grafana in production, because the homelab already has a separate, shared `monitoring` stack (Portainer stack id 16) with Prometheus, Grafana, node-exporter and cAdvisor. The same document says the design was corrected on 2026-07-12 and 2026-07-13, and points to the full history in `.claude/docs/sdlc/design/issue-43-dashboard-grafana-monitorizacion.md` (Appendix A and "Risks and open decisions", item 7).

## Constraints

- One physical host. The application's containers run on the `sportsclub-network`; the monitoring stack runs on its own network, so Docker DNS between them does not exist. Prometheus scrapes published ports on the host IP.
- The monitoring stack is shared with other homelab applications, and the application does not own it.
- A public dashboard for the thesis demo, reachable without a VPN, while the shared Grafana must not be exposed in full. The docs describe a Cloudflare Tunnel restricted by path to the public-dashboard routes.
- Production changes to the shared stack are manual steps outside this repository.

## Options considered

The repository records the chosen design and the correction history, but not the other options as such. Option B is described in the repository as what was avoided, with reasons. Option C is **considered now**.

### Option A: Reuse the existing `monitoring` stack; version dashboards, datasource and alerts as code in the repo and apply them by file provisioning (chosen)

- **Pros:** no duplicate host and container metrics; no port clashes with real services; one Grafana for the homelab; the dashboard stays reproducible from `infrastructure/grafana/`.
- **Cons:** applying the dashboard and adding scrape jobs is a manual, out-of-repo step on a shared stack; a mistake there can affect other applications (the observability doc records a production incident where Grafana entered a restart loop because of a datasource provisioning error); the application depends on the owner's homelab layout.

### Option B: Ship Prometheus, Grafana, node-exporter and cAdvisor in the production compose file (rejected in the docs)

- **Pros:** self-contained deployment; the repo would fully describe the production observability.
- **Cons:** the docs say this duplicates metrics the homelab already collects and risks port collisions with real services.

### Option C: Push metrics to a hosted service such as Grafana Cloud (considered now)

- **Pros:** no stack to operate.
- **Cons:** an external dependency and possible cost; nothing in the repository suggests this was evaluated.

## Decision

In production, `api` and `web` only expose `/metrics`. Prometheus and Grafana are those of the existing homelab `monitoring` stack. The repository keeps the dashboard, datasource and alert definitions in `infrastructure/grafana/` and `docker-compose.prod.yml` deliberately has no monitoring services. The local development compose file keeps its own stack.

## Rationale

From `docs/observability/observability.md` and the comment in `infrastructure/docker-compose/docker-compose.prod.yml`: avoid duplicating the metrics the homelab already collects, and avoid port collisions. The compose file carries an explicit "on purpose" comment so nobody adds the services back.

Not recorded: who else uses the shared stack, how the monitoring stack's ownership and change control work, and what the earlier, wrong design on 2026-07-12 assumed. Reasoning for the original (superseded) design is not recorded here; it lives in the issue #43 design file under `.claude/docs/`.

## Consequences

### Positive

- Production compose stays small and the app has no monitoring containers to maintain.
- Dashboards are code, so they can be reviewed and reapplied.
- The demo dashboard is public through a path-restricted route, without exposing the whole Grafana.

### Negative

- The production observability setup cannot be reproduced from this repository alone: it needs a scrape-config edit on the host, a provisioning step in the shared Grafana and a Cloudflare tunnel rule (documented as manual steps in `observability.md`).
- The doc records that issues #42 and #43 were closed on GitHub before the manual production work was done, so "closed" did not mean "working in production" until 2026-07-14.
- Scrape targets use a fixed host IP and ports (`192.168.1.100:5240` and `:5123`), which breaks if the host address changes.
- The datasource must have a distinct name (`SportsClubEventManager - Prometheus`) to avoid a provisioning clash with the existing one.

## Risks

| Risk | Likelihood | Impact | Mitigation or early signal |
|---|---|---|---|
| Provisioning change breaks the shared Grafana | Happened once (documented incident) | Medium to high, as it affects other apps | Follow the step-by-step guide; use distinct datasource names |
| Host IP or published ports change and scraping silently stops | Medium (inferred) | Medium | The `up` metric per job in Prometheus |
| Public dashboard route exposes more than intended | Low | Medium | Path-restricted Cloudflare rule with a catch-all 404, as documented |

## Principles applied

- [P1. Simplicity over complexity](https://github.com/AlejBlasco/tech-lead-playbook/blob/main/docs/principles.md): do not run a second copy of what already exists.
- [P3. Trade-offs are explicit](https://github.com/AlejBlasco/tech-lead-playbook/blob/main/docs/principles.md): the cost, a manual out-of-repo step, is spelled out in the observability guide.

## Revisit triggers

- The homelab `monitoring` stack is retired, moved or renamed.
- The application is deployed anywhere other than this homelab.
- A second manual provisioning incident on the shared Grafana.
- The scrape targets change address or port more than once.
