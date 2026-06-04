# A11y — Accessibility for Umbraco
## Requirements Document & Development Plan

| | |
|---|---|
| **Product name (display)** | A11y — Accessibility for Umbraco |
| **Package ID (NuGet / manifest)** | `Knowit.Umbraco.A11y` |
| **Target platform** | Umbraco 14+ (primary target: 17 LTS) |
| **Document version** | 0.2 (draft for review) |
| **Date** | 2026-06-01 |
| **Status** | Draft — for internal review |
| **Owner** | _[assign]_ |
| **Authoring note** | This document is a draft. |

---

## Part A — Requirements Document

### 1. Purpose and background

**Fact.** Umbraco 14 replaced the AngularJS backoffice with "Bellissima," built on Web Components, Lit and TypeScript. Legacy backoffice extensions must be rewritten against the new extension API. Umbraco 17 is the current LTS, and Umbraco 13 reaches end of life at the end of 2026.

**Fact.** The European Accessibility Act (EAA) became enforceable in mid-2025. For a large share of EU public-sector and private organisations, conformance with WCAG 2.1 AA (via the harmonised standard EN 301 549) is now a legal obligation rather than a nice-to-have. Most accessibility defects on Umbraco sites originate in editorial content (missing alt text, poor heading structure, low-contrast inline styling, non-descriptive link text), not in the developer-built templates.

**Interpretation.** The backoffice rewrite reset the package field: most established accessibility tooling targeted the old AngularJS editor and either hasn't been ported or was ported superficially. There is therefore a window to ship a Bellissima-native accessibility checker into a market that has a clear, regulation-driven reason to install it.

**Recommendation.** Build a package that checks content at editing time, can gate publishing on severity, and produces site-wide audit evidence — positioned first at the EU/Nordic market (including Denmark, where Umbraco adoption is high).

### 2. Goals and non-goals

**Goals**
- Catch the most common editorial accessibility defects before content is published.
- Give editors clear, plain-language guidance with a path to fix, not just error codes.
- Give compliance owners exportable, dated evidence of accessibility status over time.
- Be a first-class Bellissima citizen: fast, themed, keyboard-accessible, localised.

**Non-goals (v1.0)**
- Not a full template/theme code auditor — front-end markup produced by developers is out of editorial control and out of scope for the editor-facing checks (though the full-page scan will surface such issues for reference).
- Not a legal certification — A11y produces evidence and reduces risk; it does not certify conformance.
- Not an AI content generator in v1.0 (AI-assisted remediation is a deliberately separated later module — see §8 and Phase 7).

### 3. Stakeholders and target users

| User | Need |
|---|---|
| Content editors | Inline, understandable warnings while writing; suggested fixes |
| Editorial leads / compliance officers | Site-wide score, trend over time, exportable reports |
| Developers / implementation agencies | Easy install, configurable rules, CI-friendly checks, sane defaults |
| Umbraco HQ / Marketplace | A well-behaved, well-documented, secure package |

### 4. Scope

**In scope (v1.0)**
- Editing-time checks on content (rich-text, media, links, headings, page metadata).
- Configurable publish gate (warn-only, or block above a severity threshold, with authorised override).
- Site section dashboard: current score, defect breakdown, trend, export.
- Full-page automated scan via content preview rendering.
- Danish and English localisation.

**Out of scope (v1.0)**
- Automated remediation / AI fixes (Phase 7, optional).
- Non-content surfaces (forms built by third-party packages, embedded iframes' internal content).
- Manual-only WCAG criteria that cannot be automatically tested (these are flagged as "needs manual review," never silently passed).

### 5. Functional requirements

| ID | Requirement | Priority |
|---|---|---|
| FR-01 | A workspace view on document workspaces shows accessibility results for the current page. | Must |
| FR-02 | Checks run on the content model where possible without rendering: missing/empty `alt` on media, non-descriptive link text ("click here"), heading-level skips within rich-text fields, empty headings, language attribute presence. | Must |
| FR-03 | A full-page scan renders the page via Umbraco's preview and runs a DOM-based ruleset (contrast, ARIA, landmarks, etc.). | Must |
| FR-04 | Each finding states: the WCAG success criterion, severity, the affected element/field, plain-language explanation, and a concrete fix suggestion. | Must |
| FR-05 | Findings deep-link to the relevant property/field so the editor can jump straight to the fix. | Should |
| FR-06 | A server-side, cancellable publish handler enforces a configurable policy: off / warn / block-above-threshold. | Must |
| FR-07 | When publishing is blocked, an authorised user can override with a recorded justification (human-in-the-loop; the decision and reason are logged). | Must |
| FR-08 | A dashboard in a dedicated section shows site-wide score, defects by type and severity, trend over time, and worst-offending pages. | Must |
| FR-09 | Site-wide audit can run on demand and on a schedule (background job), and integrates with Umbraco Health Checks. | Should |
| FR-10 | Reports are exportable (PDF and CSV) with date stamps for compliance evidence. | Should |
| FR-11 | Rules are individually toggleable and severity-configurable via appSettings and/or a settings UI. | Must |
| FR-12 | The package exposes a read-only API/CLI surface so checks can run in CI pipelines. | Could |

### 6. Non-functional requirements

| ID | Requirement |
|---|---|
| NFR-01 | Editing-time content-model checks complete in under ~300 ms for a typical page; full-page scans run asynchronously and never block the editor UI. |
| NFR-02 | The tool's own UI must itself meet WCAG 2.1 AA and be fully keyboard-operable (credibility requirement). |
| NFR-03 | Compatible with Umbraco 14, 15, 16 and 17 LTS; CI matrix covers all supported majors. Primary target is 17 LTS. |
| NFR-04 | Localisable; ships with Danish (da-DK) and English (en-US). Uses metric/ISO conventions. |
| NFR-05 | No content or scan data leaves the customer environment by default. Any future external service (e.g. AI) is opt-in, documented, and off by default (GDPR / data-residency). |
| NFR-06 | Secure by default: no new unauthenticated endpoints; respects Umbraco user permissions; override action restricted to a configurable user group. |
| NFR-07 | Installable via NuGet, listed on the Umbraco Marketplace, semver-versioned. |

### 7. Standards and compliance basis

- **WCAG 2.1 AA** — the success-criteria target.
- **EN 301 549** — the harmonised European standard that operationalises WCAG for the EAA.
- **EAA (European Accessibility Act)** — the regulatory driver for the EU/Nordic market.

A11y maps each automated rule to a specific WCAG success criterion and clearly distinguishes "automatically failed," "automatically passed," and "requires manual review."

### 8. Technical architecture and constraints

**Backoffice (client) — Lit / TypeScript**
- A **workspace view** (FR-01) registered via extension manifest, rendered as a Lit web component.
- A **dashboard** + **section** (FR-08) for site-wide reporting.
- Editing-time content-model checks run client-side against the current workspace context.
- Full-page scans (FR-03) render the page through Umbraco preview in a sandboxed iframe and run a DOM ruleset.

**Rules engine.** Two complementary layers:
1. Lightweight, purpose-built content-model rules (alt text, link text, heading order) — no rendering needed.
2. A DOM-based engine for the full-page scan. The pragmatic choice is the de-facto open-source standard `axe-core`.
   - **Constraint / decision needed:** `axe-core` is licensed MPL-2.0 (file-level copyleft, commercially usable with attribution). Legal/licensing sign-off is required before adoption; the alternative is a bespoke ruleset, which is materially more expensive and risks lower accuracy. Recommendation: adopt `axe-core` subject to licence review.

**Server (C# / .NET)**
- A cancellable `ContentPublishingNotification` handler implements the publish gate (FR-06/07).
- A background job (hosted service / recurring task) runs scheduled site-wide audits and persists results.
- A custom Health Check surfaces overall status in Settings.
- Results persisted in a dedicated table (custom migration) for trend reporting.

**AI module (Phase 7, optional, governed).** AI-assisted remediation (e.g. suggested alt text, rewritten link text) is deliberately separated. If built, it must, per governance policy: keep a human in the loop (suggestions only, never auto-apply), clearly label all AI-generated output as such in the UI and in any exported deliverable, let the customer choose the model/provider, and remain off by default with no data egress unless explicitly enabled.

### 9. Naming, dependencies and licensing

**Package naming.** Display name: **A11y — Accessibility for Umbraco**. NuGet / manifest ID: `Knowit.Umbraco.A11y`. The `Umbraco.*` ID prefix is reserved to Umbraco HQ on NuGet (third parties cannot publish under it, and it would imply official endorsement), so the established community convention `{Vendor}.Umbraco.{Feature}` is used. The Umbraco package manifest `id` should match the NuGet ID; the friendly `name` field carries the display title. Confirm `Knowit.Umbraco.A11y` is free on NuGet and clear of clashes on the Umbraco Marketplace before first publish.

**Dependencies**

- Umbraco CMS 14+ (peer dependency).
- Bellissima UI toolchain: Vite, TypeScript, Lit, Umbraco UI Library.
- `axe-core` (MPL-2.0) — pending licence sign-off.
- A PDF generation library for exports (licence to be confirmed).

### 10. Assumptions, risks and dependencies

| Risk | Impact | Mitigation |
|---|---|---|
| `axe-core` licensing unacceptable to legal | High | Early licence review in Phase 0; fallback to bespoke ruleset (re-estimate). |
| Bellissima extension API still evolving across majors | Medium | Target 17 LTS; abstract Umbraco-version-specific code; maintain CI matrix. |
| Full-page scan accuracy limited by preview fidelity | Medium | Combine content-model checks with DOM scan; document known limitations. |
| Editors perceive the tool as nagging / blocking | Medium | Default to warn-only; make blocking opt-in; plain-language guidance and quick fixes. |
| An incumbent ports a popular legacy package first | Medium | Move quickly to a beta; differentiate on UX, Nordic localisation and compliance reporting. |

### 11. Success metrics (post-launch)

- Marketplace installs and active-install retention.
- Median reduction in automatically-detectable defects per site between install and 90 days.
- Editor adoption (share of publishes that pass through A11y).
- Qualitative: agency feedback, community sentiment, conversion to paid tier (if freemium).

---

## Part B — Development Plan

### B.1 Approach and team

- **Methodology:** iterative, two-week sprints, with a public beta on the Marketplace before v1.0 GA.
- **Indicative team:**
  - 1 backend .NET developer (publish gate, jobs, persistence, Health Check)
  - 1–2 frontend developers (Lit/TS workspace view, dashboard, scan integration)
  - Part-time QA / accessibility specialist (rule validation, manual-criteria mapping, tool's own a11y)
  - Part-time product/PM (scope, Marketplace, docs, go-to-market)

### B.2 MVP definition (the beta milestone)

The MVP is the smallest release that delivers real value and validates demand:
- Workspace view with content-model checks (FR-01, FR-02, FR-04, FR-05).
- Full-page scan via preview (FR-03).
- Configurable publish gate with override (FR-06, FR-07).
- Basic section dashboard (FR-08, without full trend history).
- English + Danish (NFR-04).

### B.3 Phased plan and steps

| Phase | Focus | Key steps & deliverables |
|---|---|---|
| **P0 — Discovery & validation** | De-risk before building | Marketplace/competitor scan; `axe-core` licence review; confirm rule set and WCAG mapping; validate demand with 3–5 agencies/editors; spike a Bellissima workspace view; finalise scope. |
| **P1 — Foundation** | Scaffolding | Vite/TS/Lit package skeleton; extension manifests; CI matrix (v14–v17); NuGet packaging skeleton; persistence schema + migration; logging/telemetry plumbing. |
| **P2 — Core content-time checks (MVP core)** | Editor value | Content-model rules (alt text, link text, heading order, language, empty headings); workspace view UI with findings, severities, WCAG mapping, deep-links to fields; unit tests per rule. |
| **P3 — Publish gate + basic dashboard → Beta** | Gating & reporting | Full-page scan via preview + DOM engine; cancellable publish handler (off/warn/block); authorised override with logged justification; basic section dashboard; **public beta release on Marketplace**. |
| **P4 — Site-wide audit + full ruleset** | Compliance depth | Scheduled background audit; Health Check integration; trend persistence and charts; complete WCAG 2.1 AA rule coverage; "needs manual review" handling. |
| **P5 — Localisation, polish, self-accessibility** | Quality & credibility | da-DK/en-US finalised; the tool's own UI audited to WCAG 2.1 AA and keyboard-tested; PDF/CSV export; rule configuration UI; documentation. |
| **P6 — Hardening & GA** | Launch | Beta feedback fixes; performance tuning (NFR-01); security review (NFR-06); accessibility regression suite; **v1.0 GA** + launch content. |
| **P7 — AI remediation (optional)** | Differentiator | Governed, opt-in AI suggestions (labelled, human-in-the-loop, customer-chosen model, off by default). Scoped only after v1.0 demand is confirmed. |

### B.4 Milestones

- **M1 — Go/no-go** (end P0): licensing cleared, demand validated, scope locked.
- **M2 — Public beta** (end P3): MVP live on Marketplace.
- **M3 — v1.0 GA** (end P6): full WCAG 2.1 AA coverage, localised, reporting.

### B.5 Effort and budget

Effort and budget are intentionally not estimated here. Budget is a function of blended day rate and validated effort — establish both with the team before any commitment.

### B.6 Definition of done (v1.0)

- All "Must" functional requirements implemented and tested.
- NFR-01 (performance), NFR-02 (tool's own a11y), NFR-03 (version matrix) verified in CI.
- da-DK and en-US complete.
- Documentation published; package on NuGet and listed on the Umbraco Marketplace.
- Beta feedback triaged and blocking issues resolved.

---

## References

- Umbraco — Extension Types (backoffice): https://docs.umbraco.com/umbraco-cms/customizing/extending-overview/extension-types
- Umbraco — Extension Manifest: https://docs.umbraco.com/umbraco-cms/14.latest/customizing/extending-overview/extension-registry/extension-manifest
- Umbraco — Creating your First Extension: https://docs.umbraco.com/umbraco-cms/14.latest/tutorials/creating-your-first-extension
- Umbraco 17 LTS release notes: https://umbraco.com/blog/umbraco-17-lts-release/
- W3C WCAG 2.1: https://www.w3.org/TR/WCAG21/
- EN 301 549 / European Accessibility Act (background reading via official EU sources)

_Standards references (WCAG, EN 301 549, EAA) should be confirmed against the authoritative published texts before being cited in any client-facing deliverable._
