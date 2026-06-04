# A11y — Accessibility for Umbraco
## Architecture & Step-by-Step Build Plan

| | |
|---|---|
| **Package ID** | `Knowit.Umbraco.A11y` |
| **Primary target** | Umbraco 17 LTS (.NET 10) |
| **Companion doc** | `REQUIREMENTS.md` (v0.2) |
| **Document version** | 0.1 (draft) |
| **Date** | 2026-06-01 |

This document turns the requirements into (A) a concrete software architecture and (B) a step-by-step build plan mapped to the phases in `REQUIREMENTS.md` Part B. Throughout, **Fact**, **Interpretation** and **Recommendation** are kept distinct per governance policy.

---

## 0. Facts that change the plan before we start

**Recommendation.** Target **Umbraco 17 LTS as the single primary**

**Fact (axe-core licence).** axe-core ships under **MPL-2.0** (file-level copyleft); consumed as an unmodified npm dependency it imposes no copyleft obligation on our own source and is freely distributable. Source: [axe-core LICENSE](https://github.com/dequelabs/axe-core/blob/develop/LICENSE). Legal sign-off remains a P0 gate (Decision D3).

---

## 1. Architecture at a glance

```
┌───────────────────────────────────────────────────────────────────────┐
│  BACKOFFICE (Bellissima · Lit · TypeScript · Vite)                      │
│                                                                         │
│  Workspace View      Section + Dashboard     Settings/Rules    Override │
│  (per document)      (site-wide reporting)    config UI         dialog  │
│        │                    │                     │               │     │
│        └─────────── generated TS client (@hey-api/openapi-ts) ────┘     │
│        │                                                                │
│  Full-page scan: preview rendered in sandboxed iframe → axe-core run    │
└───────────────────────────────│────────────────────────────────────────┘
                                 │  Umbraco Management API (HTTPS, authed)
┌────────────────────────────────▼───────────────────────────────────────┐
│  SERVER (C# / .NET 10)                                                  │
│                                                                         │
│  Management API controllers  ── orchestrate ──┐                         │
│        [MapToApi("management")]                │                        │
│                                                ▼                        │
│  ┌─────────────────────┐   ┌──────────────────────────────────────┐    │
│  │ Umbraco integration │   │ Knowit.Umbraco.A11y.Core (no Umbraco) │    │
│  │  · Publish gate     │──▶│  · Content-model rules engine        │    │
│  │    (ContentPublishing│   │  · WCAG rule registry + severities   │    │
│  │     Notification)    │   │  · Finding / Result models           │    │
│  │  · Recurring audit   │   │  · axe-rule → WCAG mapping table      │    │
│  │    job               │   └──────────────────────────────────────┘    │
│  │  · Health Check      │                                              │
│  │  · Content adapter   │   Persistence: MigrationPlan + NPoco DTOs    │
│  │    (IContent→neutral)│   via ICoreScopeProvider                     │
│  └─────────────────────┘                                              │
│                                ▼                                        │
│            Custom tables: scan results · findings · audit runs ·        │
│                           override log                                  │
└──────────────────────────────────────────────────────────────────────┘
```

**Design principle.** The accessibility *rules* are the asset; the Umbraco bindings are replaceable plumbing. So the rule engine lives in a **dependency-free `.Core` project**, and *everything Umbraco* (publish gate, audit job, content extraction, persistence, API) depends on Core, never the reverse. This makes rules unit-testable, reusable from CI (FR-12), and survivable across Umbraco majors.

---

## 2. Solution / project layout

A single solution, **one shipped NuGet package** (`Knowit.Umbraco.A11y`, a Razor Class Library carrying both the C# and the compiled client assets), plus non-shipped support projects.

```
Knowit.Umbraco.A11y.sln
├─ src/
│  ├─ Knowit.Umbraco.A11y.Core/        # netstandard2.0/net10 — NO Umbraco deps
│  │     Rules/  Models/  Wcag/  Mapping/        (the engine + registry)
│  ├─ Knowit.Umbraco.A11y/             # the SHIPPED RCL package (net10.0)
│  │     Composing/    (composers, DI)
│  │     Gating/       (ContentPublishingNotification handler, policy, override)
│  │     Jobs/         (IRecurringBackgroundJob audit)
│  │     Health/       (HealthCheck)
│  │     Persistence/  (MigrationPlan, migrations, NPoco DTOs, repositories)
│  │     Api/          (ManagementApiControllerBase controllers)
│  │     Adapters/     (IContent → Core neutral model; RTE/HTML parsing)
│  │     Configuration/(A11yOptions bound from appSettings)
│  │     wwwroot/      (Vite build output + umbraco-package.json)  ← static web assets
│  └─ Client/                          # Vite/TS/Lit workspace (builds → ../A11y/wwwroot)
│        src/  workspace-view/  dashboard/  section/  settings/  scan/  api/(generated)  lang/
├─ tests/
│  ├─ Knowit.Umbraco.A11y.Core.Tests/  # rule unit tests (fast, no Umbraco)
│  └─ Knowit.Umbraco.A11y.Tests/       # integration: gate, migration, API
└─ test-site/
   └─ Knowit.Umbraco.A11y.TestSite/    # a real Umbraco 17 site for dev & manual QA (not shipped)
```

**Fact.** The recommended packaging for a multi-asset backoffice extension distributed via NuGet is a **Razor Class Library with static web assets**; the manifest `umbraco-package.json` is placed in the Vite `public/` folder so it lands at `/App_Plugins/...` (or under `wwwroot` in the RCL) after build. Toolchain: TypeScript + **Vite** + **Lit** + `@umbraco-cms/backoffice` (pinned to the Umbraco version). Source: [Vite package setup](https://docs.umbraco.com/umbraco-cms/extend-your-project/backoffice-extensions/development-flow/vite-package-setup).

---

## 3. Frontend architecture (Bellissima)

### 3.1 Workspace View — FR-01, FR-02, FR-04, FR-05
**Fact.** Registered with manifest `type: 'workspaceView'`, scoped to document workspaces via a condition on `UMB_WORKSPACE_CONDITION_ALIAS` matching `Umb.Workspace.Document`; the element is a Lit component extending `UmbElementMixin(LitElement)`. Source: [Workspace views](https://docs.umbraco.com/umbraco-cms/customizing/extending-overview/extension-types/workspaces/workspace-views).

The view shows the current page's findings grouped by severity, each with: WCAG success criterion, severity, affected field/element, plain-language explanation, fix suggestion (FR-04), and a **deep-link** that focuses the offending property/field in the workspace (FR-05). It calls the management API on entry and after edits (debounced).

### 3.2 Full-page scan — FR-03
The view offers "Run full-page scan". It opens the page's **Umbraco preview URL in a sandboxed same-origin iframe**, injects **axe-core** into the iframe document, runs the DOM ruleset (contrast, ARIA, landmarks, etc.), maps each axe violation to a WCAG SC + A11y severity (mapping table lives in Core, mirrored to TS), renders the results, and POSTs them to the API for persistence and trend. Because preview is same-origin, the iframe DOM is script-accessible.

### 3.3 Section + Dashboard — FR-08
A dedicated backoffice **section** with a dashboard: current site score, defects by type and severity, trend over time, worst-offending pages. Pure read from the API's aggregate endpoints.

### 3.4 Settings UI — FR-11, Override dialog — FR-07, Localisation — NFR-04
- Rule toggle + severity configuration UI (mirrors `appSettings`).
- Override dialog: when a publish is blocked, an authorised user enters a justification; the dialog registers the override via the API, then retries publish.
- **Fact.** Translations register via the `localization` manifest type with `meta.culture` (`"en"`, `"da-dk"`) and a default-export key/value module. Source: [Localization extension type](https://docs.umbraco.com/umbraco-cms/customizing/extending-overview/extension-types/localization). Ship `en` + `da-dk`.

**NFR-02 (the tool's own a11y).** Build the UI exclusively from accessible Umbraco UI Library (`uui-`) components, keyboard-test every surface, and run axe against our own UI in CI as a gate.

---

## 4. Server architecture (C#)

### 4.1 Rules engine — two layers
1. **Content-model rules (`.Core`, no render):** missing/empty `alt`, non-descriptive link text ("click here"), heading-level skips, empty headings, language-attribute presence (FR-02). RTE/HTML field content is parsed with **AngleSharp** to inspect headings/links/images. Each rule implements a small `IContentRule` contract and carries a static descriptor (rule id, WCAG SC, level, default severity, auto/manual).
2. **DOM rules (axe-core, client iframe):** everything requiring layout/computed styles (contrast, ARIA, landmarks) — §3.2.

Both feed the **same `Finding` model** and the **same WCAG registry**, so reporting is uniform. The registry explicitly marks criteria that **cannot be auto-tested** as *"needs manual review" — never silently passed* (REQUIREMENTS §4, §7).

### 4.2 Content adapter
An `IContentAccessibilityModelFactory` maps `IContent` + its property editors (RTE/blocks, media pickers, link pickers, page metadata) into Core's neutral model. This is the only place that knows Umbraco property-editor shapes — isolating the most version-volatile code.

### 4.3 Publish gate — FR-06, FR-07
**Fact.** Intercept and cancel a publish via `INotificationHandler<ContentPublishingNotification>` (the *before* notification; cancel with `notification.CancelOperation(new EventMessage(...))`). `ContentPublishedNotification` is the after, non-cancelable counterpart. Register in an `IComposer` with `builder.AddNotificationHandler<ContentPublishingNotification, A11yPublishGateHandler>()`. Source: [ContentService notifications](https://docs.umbraco.com/umbraco-cms/reference/notifications/contentservice-notifications), [Notification handlers](https://docs.umbraco.com/umbraco-cms/reference/notifications/notification-handler).

Handler flow:
1. Read policy from `A11yOptions` (`Off` / `Warn` / `BlockAboveThreshold` + severity threshold).
2. Run content-model rules via Core against the adapted model.
3. `Off` → no-op. `Warn` → persist results, allow. `BlockAboveThreshold` → if any finding ≥ threshold **and** no valid override exists for this content+user, `CancelOperation` with a message listing blockers.

**Override (FR-07, human-in-the-loop, NFR-06).** A notification handler can't render UI, so the override is a two-step, server-authoritative flow:
- The backoffice surfaces blockers; an **authorised** user (membership of a configurable user group is checked server-side) submits a justification to `POST /override`, which writes an `a11yOverride` record (content key, user, reason, severity snapshot, UTC) **and** an Umbraco audit-log entry.
- The publish is retried; the gate finds a fresh, matching override record and allows the publish, logging that it proceeded under override. The decision and reason are thus recorded for compliance evidence.

### 4.4 Background audit job — FR-09
**Fact.** Implement `IRecurringBackgroundJob` (members incl. `Period`, `Delay`, `ServerRole[] ServerRoles`, `RunJobAsync()`); register with `builder.Services.AddRecurringBackgroundJob<A11yAuditJob>()`. Umbraco hosts it via `RecurringBackgroundJobHostedService` with server-role/MainDom guards. Source: [Scheduling](https://docs.umbraco.com/umbraco-cms/reference/scheduling).

The job walks published content, runs **content-model rules** server-side, and persists per-page results + an `a11yAuditRun` summary for trend. *Full DOM scanning on a schedule requires a headless browser (server has no iframe); see Decision D2 — v1 schedules content-model rules only and leaves DOM scans editor-triggered.*

### 4.5 Health Check — FR-09
**Fact.** A class inheriting `HealthCheck` decorated with `[HealthCheck(guid, Name, Description, Group)]` is auto-discovered. Source: [Health checks](https://docs.umbraco.com/umbraco-cms/extending/health-check). Surfaces overall accessibility status (e.g. count of pages above threshold) in Settings.

### 4.6 Persistence — schema & migrations
**Fact.** Create tables with a `MigrationPlan` executed via `IMigrationPlanExecutor` + `Upgrader` from an `INotificationHandler<UmbracoApplicationStartingNotification>`, injecting **`ICoreScopeProvider`** (note: U14+ changed `Upgrader.Execute` to take `ICoreScopeProvider`, not `IScopeProvider`). Data access uses **NPoco** DTOs via scopes. Source: [Database / migrations](https://docs.umbraco.com/umbraco-cms/extending/database).

Tables (initial):

| Table | Purpose |
|---|---|
| `a11yScanResult` | one row per content+culture+scan-type+run: score, run UTC, run-by, content version |
| `a11yFinding` | one row per finding: FK→scanResult, ruleId, WCAG SC, severity, status (fail/manual/pass), field/element, message, fix suggestion, deep-link |
| `a11yAuditRun` | scheduled-audit summary for trend: started/finished UTC, pages scanned, totals by severity |
| `a11yOverride` | publish-gate override evidence: content key, user, reason, severity snapshot, UTC |

### 4.7 Management API — FR-08, FR-10, FR-12
**Fact.** Controllers inherit `ManagementApiControllerBase` and are grouped with `[MapToApi("management")]`; backoffice auth is applied automatically. Swagger at `/umbraco/swagger`; the TS client is generated with **`@hey-api/openapi-ts`** and consumed via `@umbraco-cms/backoffice/http-client`. Sources: [Backoffice API tutorial](https://docs.umbraco.com/umbraco-cms/tutorials/creating-a-backoffice-api), [Custom generated client](https://docs.umbraco.com/umbraco-cms/customizing/foundation/fetching-data/custom-generated-client).

Endpoints (initial): get findings for content/culture; persist a DOM-scan result; dashboard aggregates; trend series; worst pages; run audit on demand; rule config get/set; register override; export (PDF/CSV). All are authenticated backoffice endpoints — **no new unauthenticated surface** (NFR-06).

### 4.8 Configuration — FR-11, NFR-05/06
Strongly-typed `A11yOptions` bound from an `A11y` appSettings section: policy mode + threshold, per-rule enable/severity, override user-group, audit schedule (period), export options. **No data leaves the environment by default** (NFR-05); there is no external call anywhere in v1.

---

## 5. Reporting & export — FR-10
PDF + CSV exports with date stamps (ISO `2026-06-01` technical; long form in localised prose), generated server-side from persisted results. CSV is trivial; PDF needs a library — **Decision D4** (candidate: QuestPDF, but confirm its Community/Professional licence threshold, or pick an MIT alternative). Exports are evidence artifacts → stamp generation date and the dataset's audit-run timestamp.

---

## 6. Cross-cutting: standards mapping
A single source-of-truth WCAG registry in `.Core` maps every rule (content-model and axe) to its **WCAG 2.1 AA** success criterion and classifies it **auto-fail / auto-pass / needs-manual-review**. EN 301 549 / EAA references are documentation-level and must be confirmed against authoritative texts before client-facing use (REQUIREMENTS §7).

---

## 7. Key architectural decisions (need owner sign-off)

| # | Decision | Recommendation | Why it matters |
|---|---|---|---|
| **D1** | Are content-model checks canonical **server-side (Core)** or **client-side (TS)**? | **Server-side Core is canonical**, workspace view calls the API (debounced). | One rule implementation feeds editing, the publish gate, the audit job and CI (FR-12). Client-side duplication risks drift. Local round-trip easily meets NFR-01 (~300 ms). A thin client pre-check is optional later. |
| **D2** | Scheduled audit: content-model only, or also **headless-browser DOM scan**? | **Content-model only in v1**; editor-triggered DOM scans; add headless (Playwright) DOM audits post-GA. | Server-side DOM scanning needs a real browser — significant infra/cost. Keeps v1 lean; documents the known limitation (risk register). |
| **D3** | axe-core **MPL-2.0** adoption | Adopt, subject to legal sign-off in P0. | Bespoke ruleset is far more expensive and less accurate. |
| **D4** | PDF library | Choose in P5; confirm licence (QuestPDF threshold vs MIT alternative). | Licensing/cost; export is a "Should". |
| **D5** | Override mechanism | Server-authoritative override record + audit log, gate re-checks on retry (§4.3). | Satisfies FR-07 human-in-the-loop + logged justification without UI in the notification handler. |
| **D6** | Version matrix | Primary **U17 LTS**; U16 in CI only until its EOL; abstract version-specific seams. Revise NFR-03. | U14/15 already EOL (§0); a 4-major matrix tests dead versions. |

---

## 8. Step-by-step build plan (mapped to REQUIREMENTS Part B phases)

Each phase lists concrete engineering steps.

### P0 — Discovery & validation · Milestone M1 go/no-go
1. **Legal:** axe-core MPL-2.0 sign-off (D3); PDF-library licence shortlist (D4).
2. **Confirm rule set & WCAG mapping:** finalise the v1 content-model rule list and the axe-rule→WCAG table; classify each auto/manual.
3. **Demand validation:** 3–5 agencies/editors; confirm scope and the four MVP "Must" areas.
4. **Spike:** a throwaway Bellissima `workspaceView` on a U17 test site rendering a hard-coded finding — proves toolchain + manifest + RCL packaging end-to-end.
5. **Lock decisions D1, D2, D6**; update NFR-03 with the owner.

### P1 — Foundation
1. Create the solution and project skeleton (§2): `.Core`, the RCL, `Client/` (Vite+TS+Lit), tests, `test-site` (real U17).
2. Wire the **RCL static-web-assets** packaging: Vite build → `wwwroot`, `umbraco-package.json` manifest, confirm assets load in the test site.
3. **CI matrix** (U17 primary, U16 until EOL): build, .NET tests, npm build, run axe against built UI fixtures.
4. **NuGet packaging skeleton** (semver, README, icon) — not yet published.
5. **Persistence:** `MigrationPlan` + the four tables + migration-on-startup handler (§4.6); integration test that migration runs idempotently.
6. **DI/composition** skeleton + `A11yOptions` binding (§4.8); logging plumbing.
7. **Management API skeleton:** one authed `[MapToApi("management")]` controller + Swagger group + first generated TS client (`@hey-api/openapi-ts`) wired into `Client/`.

### P2 — Core content-time checks / MVP core
1. **`.Core` engine:** `IContentRule`, `Finding`/`ScanResult` models, WCAG registry, severity model.
2. Implement rules: alt text, link text, heading order/skips, empty headings, language attribute — each with **unit tests** (this is the asset; test it hard).
3. **Content adapter** (§4.2): `IContent` + RTE/blocks/media/link parsing via AngleSharp → neutral model.
4. **API:** `GET findings for content/culture` returns Core results.
5. **Workspace view UI:** findings grouped by severity, WCAG SC, plain-language text, fix suggestion (FR-04), **deep-link to field** (FR-05).
6. Localisation scaffold (`en` + `da-dk`) for all P2 strings.

### P3 — Publish gate + full-page scan + basic dashboard → **Public beta** · Milestone M2
1. **Publish gate handler** (§4.3): policy Off/Warn/Block; `CancelOperation` on block; persist results.
2. **Override flow** (§4.3/D5): authorised-group check, `a11yOverride` + audit-log write, gate re-check on retry, override dialog UI.
3. **Full-page scan** (§3.2): preview iframe + axe-core injection + axe→WCAG mapping + persist via API.
4. **Basic section + dashboard** (FR-08): current score + defect breakdown (trend deferred to P4).
5. Integration tests for the gate (block, warn, override-allows). **Publish public beta to the Marketplace.**

### P4 — Site-wide audit + full ruleset
1. **Recurring audit job** (`IRecurringBackgroundJob`, §4.4) + `a11yAuditRun` persistence.
2. **Health Check** (§4.5).
3. **Trend** persistence + dashboard charts + worst-offending pages.
4. **Complete WCAG 2.1 AA coverage** (content-model + axe), including **"needs manual review"** surfacing.

### P5 — Localisation, polish, self-accessibility
1. Finalise `da-dk`/`en-US`; review all strings.
2. **NFR-02:** audit the tool's own UI to WCAG 2.1 AA; keyboard-test; make the in-CI axe gate on our own UI blocking.
3. **PDF/CSV export** (FR-10, D4) with date stamps.
4. **Rule configuration UI** (FR-11).
5. Documentation (install, config, rules→WCAG reference, limitations).

### P6 — Hardening & GA · Milestone M3
1. Triage beta feedback; fix blockers.
2. **Performance** (NFR-01): content-model checks < ~300 ms typical; scans async.
3. **Security review** (NFR-06): no unauthenticated endpoints, permission checks, override group enforcement.
4. **Accessibility regression suite** green in CI.
5. **v1.0 GA**: publish NuGet + Marketplace listing; launch content.

### P7 — AI remediation (optional)
Governed per policy: suggestions only (human-in-the-loop), AI output clearly labelled in UI and exports, customer-chosen model/provider, **off by default, no data egress** unless explicitly enabled. Scoped only after v1.0 demand is confirmed.

---

## 9. Requirements coverage map

| FR/NFR | Where in this architecture |
|---|---|
| FR-01 workspace view | §3.1 |
| FR-02 content-model checks | §4.1 (layer 1), §4.2 |
| FR-03 full-page DOM scan | §3.2 |
| FR-04 finding detail | §3.1, §4.1, §6 |
| FR-05 deep-link to field | §3.1 |
| FR-06 publish gate | §4.3 |
| FR-07 logged override | §4.3, §4.6 (`a11yOverride`) |
| FR-08 dashboard/section | §3.3, §4.7 |
| FR-09 scheduled audit + health check | §4.4, §4.5 |
| FR-10 PDF/CSV export | §5 |
| FR-11 rule config | §3.4, §4.8 |
| FR-12 CI surface | §1 (dep-free Core), §4.7 |
| NFR-01 performance | §7 D1, P6 |
| NFR-02 self-a11y | §3.4, P5 |
| NFR-03 versions | §0, §7 D6 |
| NFR-04 localisation | §3.4 |
| NFR-05 no data egress | §4.8 |
| NFR-06 secure by default | §4.3, §4.7 |
| NFR-07 NuGet/Marketplace | §2, P1/P6 |

---

## 10. Sources (verified 2026-06-01)
- Workspace views: https://docs.umbraco.com/umbraco-cms/customizing/extending-overview/extension-types/workspaces/workspace-views
- Vite package setup: https://docs.umbraco.com/umbraco-cms/extend-your-project/backoffice-extensions/development-flow/vite-package-setup
- ContentService notifications: https://docs.umbraco.com/umbraco-cms/reference/notifications/contentservice-notifications
- Notification handlers: https://docs.umbraco.com/umbraco-cms/reference/notifications/notification-handler
- Scheduling (recurring jobs): https://docs.umbraco.com/umbraco-cms/reference/scheduling
- Health checks: https://docs.umbraco.com/umbraco-cms/extending/health-check
- Database / migrations: https://docs.umbraco.com/umbraco-cms/extending/database
- Backoffice API tutorial: https://docs.umbraco.com/umbraco-cms/tutorials/creating-a-backoffice-api
- Custom generated TS client: https://docs.umbraco.com/umbraco-cms/customizing/foundation/fetching-data/custom-generated-client
- Localization extension type: https://docs.umbraco.com/umbraco-cms/customizing/extending-overview/extension-types/localization
- axe-core LICENSE (MPL-2.0): https://github.com/dequelabs/axe-core/blob/develop/LICENSE
- Umbraco LTS & EOL: https://umbraco.com/products/knowledge-center/long-term-support-and-end-of-life/
- Umbraco 17 LTS release: https://umbraco.com/blog/umbraco-17-lts-release/

