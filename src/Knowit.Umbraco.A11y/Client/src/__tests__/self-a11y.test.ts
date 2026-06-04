import { describe, it, expect } from "vitest";
import axe from "axe-core";

/**
 * Self-accessibility gate (NFR-02). The tool's own UI must meet WCAG 2.1 AA.
 *
 * These fixtures encode the a11y *contract* of each view — the semantic structure the `uui-`
 * components render to (table headers, labelled controls, descriptive links, headings, an
 * image-role chart with a label). axe-core runs against them in jsdom on every CI build.
 *
 * Scope: this gates the markup patterns we commit to. It does NOT render the live Lit components
 * (that needs a browser harness — the full @umbraco-cms/backoffice runtime won't load in jsdom),
 * which is a tracked follow-up. color-contrast is disabled (jsdom computes no layout/colour);
 * structural rules — labels, roles, headings, table headers, link purpose — are enforced.
 */

const FIXTURES: Record<string, string> = {
  "rules dashboard": `
    <main>
      <h1>Accessibility rules</h1>
      <p>Every rule and its WCAG criterion.</p>
      <table>
        <thead>
          <tr>
            <th scope="col">WCAG</th>
            <th scope="col">Rule</th>
            <th scope="col">Severity</th>
            <th scope="col">Type</th>
            <th scope="col">Enabled</th>
          </tr>
        </thead>
        <tbody>
          <tr>
            <td><a href="https://www.w3.org/WAI/WCAG21/quickref/#non-text-content">1.1.1 (A)</a></td>
            <td>Image is missing alternative text <code>a11y.image.missing-alt</code></td>
            <td>Serious</td>
            <td>Automatic</td>
            <td><span role="img" aria-label="Enabled">✔</span></td>
          </tr>
        </tbody>
      </table>
    </main>`,

  "overview dashboard": `
    <main>
      <h1>Accessibility overview</h1>
      <button type="button">Run audit now</button>
      <button type="button">Export CSV</button>
      <button type="button">Export PDF</button>
      <p><span>80</span> Average score</p>
      <p><span>2</span> Pages scanned</p>
      <img role="img" aria-label="Score trend over recent audits" src="data:," alt="Score trend over recent audits" />
      <h2>Worst-scoring pages</h2>
      <ul><li><a href="/umbraco/section/content/workspace/document/edit/abc">Example page</a> — 60/100 (da-DK)</li></ul>
    </main>`,

  "workspace finding": `
    <main>
      <h1>Accessibility</h1>
      <p>Accessibility score: 85. Issues to fix: 1.</p>
      <button type="button">Re-scan</button>
      <h2>Issues</h2>
      <div>
        <span>Serious</span>
        <a href="https://www.w3.org/WAI/WCAG21/quickref/#non-text-content">WCAG 1.1.1 Non-text Content (A)</a>
        <p>An image in "Body Text" has no alt text.</p>
        <p>Fix: Add concise alt text describing the image's purpose.</p>
        <p>Field: <code>bodyText</code></p>
      </div>
    </main>`,
};

async function scan(html: string): Promise<string[]> {
  document.body.innerHTML = html;
  const results = await axe.run(document.body, {
    rules: { "color-contrast": { enabled: false }, region: { enabled: false } },
  });
  return results.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.html).join(" | ")}`);
}

describe("self-accessibility (axe-core, NFR-02)", () => {
  for (const [name, html] of Object.entries(FIXTURES)) {
    it(`${name} has no structural a11y violations`, async () => {
      const violations = await scan(html);
      expect(violations).toEqual([]);
    });
  }
});
