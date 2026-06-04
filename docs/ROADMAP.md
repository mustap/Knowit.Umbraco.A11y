# A11y — Feature ideas & roadmap

| | |
|---|---|
| **Status** | Draft for discussion |
| **Date** | 2026-06-03 |
| **Scope** | Candidate features beyond the implemented P1–P6 set. Not committed. |

Throughout, **Fact**, **Interpretation** and **Recommendation** are kept distinct (governance policy).

---

## Already shipped (for context)

Content-model rules (alt, link text, headings, tables, language) over Rich Text **and** Block
List / Block Grid incl. structured link/media pickers; full-page axe-core DOM scan; publish gate
with audit-logged override; dashboard (score, breakdown, worst pages, trend); scheduled +
on-demand audit; Health Check; CSV + PDF export; per-rule config; en/da-dk; self-accessibility
CI gate; performance + security hardening.

---

## Highest value — close real gaps in daily use

### 1. Per-finding "ignore / accept" with justification
Today the only escape valve is the publish-gate override (the whole publish). Real sites always
have a few false positives or deliberate choices.

- **Interpretation.** Without per-finding dismissal, editors learn to ignore the tool.
- **Recommendation.** Let an authorised user dismiss a *specific* finding with a logged reason
  (reusing the override + audit-log pattern); dismissed findings are excluded from the score but
  retained as evidence. *High impact.*

### 2. Accessibility-statement generator (EAA)
- **Fact.** The EAA / EN 301 549 regime expects organisations to publish an accessibility
  statement; for many public bodies it is mandatory.
- **Interpretation.** The package already holds dated audit evidence (scores; criteria
  pass / fail / needs-review) — the inputs a statement needs.
- **Recommendation.** Generate a *draft* accessibility statement (compliance status, known
  issues, assessment date) from the audit data. Strong EAA differentiator. **Verify the statement
  template against the authoritative EU / EN 301 549 text before shipping.**

### 3. Video / audio + "opens in new window" rules
Cheap wins via the existing "needs manual review" pattern.

- Detect `<video>` / `<audio>` and YouTube/Vimeo `<iframe>` → require captions/transcript (WCAG 1.2.x).
- Flag `target="_blank"` links with no warning (technique G201).
- *Closes common editorial AA gaps.*

---

## Operationalising compliance

### 4. CI / CLI gate (FR-12 — the outstanding "Could")
- **Fact.** `Knowit.Umbraco.A11y.Core` is dependency-free (no Umbraco).
- **Recommendation.** Ship a small console tool (or use the read-only API) that runs the
  content-model rules in CI against a content export and fails the build above a severity
  threshold — "shift-left" so issues never reach the editor. Low risk.

### 5. Notifications / scheduled report email
Digest via Umbraco notifications (email / Slack / Teams) when the site score drops or a new
Critical appears; optionally email the PDF report to a compliance owner on the audit schedule.
Turns the dashboard from pull into push.

---

## Accuracy / UX polish

### 6. Per-document-type rule config + per-block deep-linking
Rule config is currently global and findings deep-link to the *property*. Per-doctype config and
linking straight to the offending **block** would sharpen FR-05 and reduce noise.

### 7. Additional content-model rules toward fuller WCAG 2.1 AA
Duplicate/empty button & link text, multiple/missing `h1`, fake lists, table caption/scope,
language-of-parts (3.1.2), linked-document accessibility prompts.

---

## Bigger bets

### 8. Scheduled headless-browser DOM audit (Playwright) — Decision D2
- **Fact.** Server-side DOM scanning needs a real browser; today the axe-core scan is
  editor-triggered only.
- **Recommendation.** A scheduled Playwright audit would give full AA coverage (contrast / ARIA /
  landmarks) on a cadence, not just on demand. Real value, real infra cost — pursue once demand is
  proven.

### 9. AI remediation suggestions — Phase 7 (already planned)
Suggested alt / link text / rewrites, governed: human-in-the-loop (suggestions only), AI output
clearly labelled in UI and exports, customer-chosen model/provider, off by default, no data egress
unless explicitly enabled. Scope only after v1.0 demand is confirmed.

---

## Suggested order

1. **#1 Ignore-with-justification** — makes the publish gate usable in anger.
2. **#2 Accessibility-statement generator** — the headline EAA feature.
3. **#3 video/audio + new-window rules** and **#4 CI/CLI gate** — quick, high-leverage follow-ups.
