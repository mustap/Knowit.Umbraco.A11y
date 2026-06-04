# A11y — Accessibility for Umbraco

Accessibility checker for the Umbraco backoffice. A11y catches the most common editorial
WCAG 2.1 AA defects **at editing time**, can **gate publishing** on severity, and produces
**site-wide audit evidence** for compliance with the European Accessibility Act (EAA).

> **Primary target:** Umbraco 17 LTS (.NET 10). See [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md)
> for the full design and [`docs/REQUIREMENTS.md`](docs/REQUIREMENTS.md) for scope.

## Status

Pre-release (`0.1.0`). Implemented through **P5**: editor checks, publish gate, full-page scan,
dashboard, scheduled + on-demand audit, Health Check, per-rule config, CSV + PDF export and
localisation. Remaining: GA hardening (P6).

## Features

- **Workspace view** on every document — content-model findings (missing alt, non-descriptive
  links, heading order, empty/no-table-header, poor alt, page language) with WCAG criterion,
  plain-language message, fix suggestion and the field to fix (FR-01/02/04/05). Scans Rich Text
  **and rich text nested inside Block List / Block Grid** content.
- **Full-page scan** — runs `axe-core` against the page preview for contrast/ARIA/landmarks (FR-03).
- **Publish gate** — off / warn / block-above-severity, with an authorised, audit-logged
  override (FR-06/07).
- **Dashboard** — site score, defects by severity/rule, worst pages, score trend; **Run audit now**
  and **Export CSV** actions (FR-08/09/10).
- **Scheduled + on-demand site-wide audit** and a **Health Check** in Settings (FR-09).
- **Per-rule configuration** — enable/disable and override severity via appSettings (FR-11);
  an **Accessibility rules** dashboard shows the effective state.
- **Localised** in English and Danish (NFR-04).

## Repository layout

```
src/
  Knowit.Umbraco.A11y.Core/   Dependency-free accessibility rules engine (no Umbraco).
  Knowit.Umbraco.A11y/        The shipped Umbraco RCL package (C# + built client assets).
    Client/                   Vite + TypeScript + Lit backoffice client.
tests/
  *.Core.Tests/               Fast rule unit tests.
  *.Tests/                    Package wiring / integration checks.
test-site/                    A real Umbraco 17 site for local dev & manual QA (not shipped).
```

## Building

### Backend (.NET)

```bash
dotnet build         # build everything
dotnet test          # run all tests
dotnet pack src/Knowit.Umbraco.A11y/Knowit.Umbraco.A11y.csproj -c Release
```

### Backoffice client (TypeScript / Lit)

```bash
cd src/Knowit.Umbraco.A11y/Client
npm install --legacy-peer-deps
npm run build        # emits to ../wwwroot/App_Plugins/KnowitUmbracoA11y
```

The compiled assets in `wwwroot/App_Plugins/` are **build output** and are git-ignored; CI and
`dotnet pack` rebuild them.

### Regenerating the API client

With the test site running (`dotnet run` in `test-site/...`):

```bash
cd src/Knowit.Umbraco.A11y/Client
npm run generate-client   # reads /umbraco/swagger/knowitumbracoa11y/swagger.json
```

## Running the test site

```bash
cd test-site/Knowit.Umbraco.A11y.TestSite
dotnet run
```

On first run, complete the Umbraco install wizard. The package registers an **Accessibility**
dashboard in the Content section and creates its database tables automatically on startup.

## Configuration

All options live under the `A11y` section in `appsettings.json` (everything has a safe default —
warn-only, no data leaves the environment):

```jsonc
{
  "A11y": {
    "PublishGate": "Warn",          // Off | Warn | BlockAboveThreshold
    "BlockThreshold": "Serious",    // Info | Minor | Moderate | Serious | Critical
    "OverrideUserGroup": "",        // user group allowed to override a blocked publish (admins always may)
    "OverrideWindow": "00:05:00",   // how long a recorded override stays valid
    "AuditInterval": "1.00:00:00",  // background audit cadence
    "Rules": {                        // per-rule overrides (FR-11)
      "a11y.image.missing-alt": { "Enabled": true, "Severity": "Serious" }
    }
  }
}
```

### Publish gate & overrides (FR-06 / FR-07)

When `PublishGate` is `BlockAboveThreshold`, a publish is cancelled if any finding meets
`BlockThreshold`. An authorised user (an administrator, or a member of `OverrideUserGroup`) can
record an override with a justification from the **Accessibility** view; the justification is
written to both the `a11yOverride` table and the Umbraco audit log, then the user retries the
publish.

**Override lifecycle (current behaviour):** a recorded override is honoured for **any** publish
of that content by that user within `OverrideWindow` (default 5 minutes), after which it lapses
automatically. There is intentionally **no explicit "cancel"** — to abandon an override, simply
don't publish and let it expire. Note that within the window the override is reusable, so a
second publish during that time also passes. Tighten this (single-use / revocable / invalidate-
on-edit) by revisiting the gate if your governance requires it.

## Reports (FR-10)

The dashboard's **Export CSV** action downloads all current findings (one row per finding, with the
content name, public URL, scan date and a date-stamped filename). **Export PDF** downloads a styled report: a summary
(average score, pages, issues by severity) followed by **per-page detail** — each page's findings
(severity, WCAG criterion, message, fix, field), with the **WCAG criterion linked** to its W3C/axe
help and the **page name linked** to its document editor. Both are compliance evidence. PDF
generation uses PDFsharp/MigraDoc (MIT) with an **embedded DejaVu Sans** font (see
`Fonts/DejaVu-LICENSE.txt`) so it renders identically on Windows, Linux and macOS.

## Accessibility of this tool (NFR-02)

The package's own backoffice UI must itself meet WCAG 2.1 AA. It is built entirely from accessible
Umbraco UI Library (`uui-`) components, uses semantic structure (tables with header cells, real
buttons/links with text labels, `role="img"` + label on the trend chart, icon `label`s), and is
keyboard-operable. Scores and counts are screen-reader exposed (no `aria-hidden` on meaningful
values).

> **CI gate:** a blocking `axe-core` check (vitest + jsdom) runs on every build against each view's
> a11y contract (`npm test` in `Client/`). Gating the *live-rendered* Lit components additionally
> needs a browser harness (Playwright against a running backoffice) — a tracked follow-up — so the
> components themselves are also covered by manual keyboard + screen-reader QA.

## Security (NFR-06)

- **No unauthenticated surface** — every endpoint is a backoffice Management API route requiring
  Content-section access; the override action additionally requires admin/the configured group,
  and running an on-demand audit requires admin (both enforced server-side).
- **No data egress** — the package makes no external calls; all data stays in the customer database.
- **No SQL injection** — all data access uses parameterised NPoco queries.
- **No stored XSS** — finding text is returned as JSON and rendered through Lit (auto-escaped);
  raw element snippets are never injected into the backoffice DOM.
- **CSV/formula-injection-safe exports** — exported cells beginning with `= + - @` are neutralised.
- **Bounded input** — the DOM-scan endpoint caps persisted findings to guard against oversized payloads.

Known v1 limitations: authorisation is at the Content-section level (not per-node); a CPU-cost
rate limit on exports/audit is a future hardening.

## Licence

MIT (this package). Bundles `axe-core` (MPL-2.0) for the full-page DOM scan — see `ARCHITECTURE.md` §7 D3.

