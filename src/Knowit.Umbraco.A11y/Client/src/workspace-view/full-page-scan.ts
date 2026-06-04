import type { AxeResults, Result } from "axe-core";
import type { DomFindingInput } from "./types.js";

/**
 * Runs the axe-core DOM ruleset (FR-03) against the page's Umbraco preview, loaded in an
 * off-screen same-origin iframe so axe can evaluate computed styles (contrast), ARIA and
 * landmarks. Returns the violations normalised to the shape the server persists.
 *
 * NOTE: this depends on the preview URL rendering same-origin so the iframe document is
 * script-accessible. Preview fidelity is a documented limitation (ARCHITECTURE.md risk register).
 */
export async function runFullPageScan(previewUrl: string): Promise<DomFindingInput[]> {
  const iframe = document.createElement("iframe");
  iframe.style.cssText =
    "position:fixed;left:-10000px;top:0;width:1280px;height:900px;border:0;";
  document.body.appendChild(iframe);

  try {
    await new Promise<void>((resolve, reject) => {
      iframe.addEventListener("load", () => resolve(), { once: true });
      iframe.addEventListener("error", () => reject(new Error("Preview failed to load")), {
        once: true,
      });
      iframe.src = previewUrl;
    });

    // Give client-side rendering a moment to settle before evaluating.
    await new Promise((r) => setTimeout(r, 500));

    const doc = iframe.contentDocument;
    if (!doc) {
      throw new Error("Preview document is not accessible (cross-origin?)");
    }

    // Loaded on demand so the ~900 KB axe-core bundle is only fetched when a scan is run.
    const axe = (await import("axe-core")).default;
    const results: AxeResults = await axe.run(doc);
    return results.violations.map(mapViolation);
  } finally {
    iframe.remove();
  }
}

function mapViolation(v: Result): DomFindingInput {
  const node = v.nodes[0];
  return {
    ruleId: `axe.${v.id}`,
    wcagCriterion: wcagNumberFromTags(v.tags),
    wcagName: v.help,
    wcagLevel: wcagLevelFromTags(v.tags),
    wcagUrl: v.helpUrl,
    severity: severityFromImpact(v.impact),
    message: v.description,
    element: node?.html ?? null,
    fixSuggestion: node?.failureSummary ?? null,
  };
}

/** axe impact (minor/moderate/serious/critical) → our Severity name. */
function severityFromImpact(impact: string | null | undefined): string {
  switch (impact) {
    case "critical":
      return "Critical";
    case "serious":
      return "Serious";
    case "moderate":
      return "Moderate";
    case "minor":
      return "Minor";
    default:
      return "Info";
  }
}

/** Pull a "1.1.1"-style criterion number from axe tags like "wcag111". */
function wcagNumberFromTags(tags: string[]): string {
  for (const tag of tags) {
    const m = /^wcag(\d)(\d)(\d+)$/.exec(tag);
    if (m) {
      return `${m[1]}.${m[2]}.${m[3]}`;
    }
  }
  return "";
}

/** Level from tags "wcag2a"/"wcag2aa"/"wcag2aaa". */
function wcagLevelFromTags(tags: string[]): string {
  if (tags.includes("wcag2aaa")) return "AAA";
  if (tags.includes("wcag2aa")) return "AA";
  if (tags.includes("wcag2a")) return "A";
  return "AA";
}
