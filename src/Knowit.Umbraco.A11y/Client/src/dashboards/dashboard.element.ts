import {
  LitElement,
  css,
  html,
  nothing,
  customElement,
  state,
} from "@umbraco-cms/backoffice/external/lit";
import { UmbElementMixin } from "@umbraco-cms/backoffice/element-api";
import { client } from "../api/client.gen.js";

interface CountItem {
  key: string;
  count: number;
}
interface WorstPage {
  contentKey: string;
  name: string;
  culture?: string | null;
  score: number;
}
interface TrendPoint {
  date: string;
  averageScore: number;
  totalFindings: number;
  pagesScanned: number;
}
interface DashboardResponse {
  pagesScanned: number;
  averageScore: number;
  totalFailures: number;
  bySeverity: CountItem[];
  byRule: CountItem[];
  worstPages: WorstPage[];
  trend: TrendPoint[];
}

/**
 * Site-wide accessibility dashboard (FR-08): current average score, defect breakdown by severity
 * and rule, and the worst-offending pages, computed from the latest persisted scans. Trend over
 * time arrives in P4.
 */
@customElement("a11y-dashboard")
export class A11yDashboardElement extends UmbElementMixin(LitElement) {
  @state() private _loading = true;
  @state() private _running = false;
  @state() private _data?: DashboardResponse;

  override connectedCallback() {
    super.connectedCallback();
    void this.#load();
  }

  async #load() {
    this._loading = true;
    const { data, error } = await client.get({
      url: "/umbraco/knowitumbracoa11y/api/v1/dashboard",
      security: [{ scheme: "bearer", type: "http" }],
    });
    this._loading = false;
    if (!error) {
      this._data = data as DashboardResponse;
    }
  }

  async #runAudit() {
    this._running = true;
    await client.post({
      url: "/umbraco/knowitumbracoa11y/api/v1/audit/run",
      security: [{ scheme: "bearer", type: "http" }],
    });
    this._running = false;
    await this.#load();
  }

  async #exportCsv() {
    const { data, error } = await client.get({
      url: "/umbraco/knowitumbracoa11y/api/v1/export/csv",
      security: [{ scheme: "bearer", type: "http" }],
      parseAs: "text",
    });
    if (error || typeof data !== "string") {
      return;
    }
    const url = URL.createObjectURL(new Blob([data], { type: "text/csv" }));
    const a = document.createElement("a");
    a.href = url;
    a.download = `a11y-findings-${new Date().toISOString().slice(0, 10)}.csv`;
    a.click();
    URL.revokeObjectURL(url);
  }

  async #exportPdf() {
    const { data, error } = await client.get({
      url: "/umbraco/knowitumbracoa11y/api/v1/export/pdf",
      security: [{ scheme: "bearer", type: "http" }],
      parseAs: "blob",
    });
    if (error || !(data instanceof Blob)) {
      return;
    }
    const url = URL.createObjectURL(data);
    const a = document.createElement("a");
    a.href = url;
    a.download = `a11y-report-${new Date().toISOString().slice(0, 10)}.pdf`;
    a.click();
    URL.revokeObjectURL(url);
  }

  render() {
    if (this._loading) {
      return html`<uui-box><uui-loader></uui-loader></uui-box>`;
    }
    if (!this._data || this._data.pagesScanned === 0) {
      return html`<uui-box headline="A11y — Accessibility for Umbraco">
        <p>${this.localize.term("a11y_dash_empty")}</p>
        ${this.#auditButton()}
      </uui-box>`;
    }

    const d = this._data;
    return html`
      <uui-box headline=${this.localize.term("a11y_dash_title")}>
        <div slot="header-actions">${this.#auditButton()}</div>
        <div class="summary">
          <div class="metric metric-score band-${this.#scoreBand(d.averageScore)}">
            <span class="num">${d.averageScore}</span>
            <span class="label">${this.localize.term("a11y_dash_avgScore")}</span>
          </div>
          <div class="metric">
            <span class="num">${d.pagesScanned}</span>
            <span class="label">${this.localize.term("a11y_dash_pages")}</span>
          </div>
          <div class="metric">
            <span class="num">${d.totalFailures}</span>
            <span class="label">${this.localize.term("a11y_dash_failures")}</span>
          </div>
        </div>
      </uui-box>

      ${this.#renderTrend(d.trend)}
      ${this.#countBox("a11y_dash_bySeverity", d.bySeverity)}
      ${this.#countBox("a11y_dash_byRule", d.byRule)}

      <uui-box headline=${this.localize.term("a11y_dash_worst")}>
        ${d.worstPages.length === 0
          ? html`<p>${this.localize.term("a11y_noIssues")}</p>`
          : html`<uui-ref-list>
              ${d.worstPages.map(
                (p) => html`<uui-ref-node
                  name=${p.name}
                  detail=${p.culture ?? "invariant"}
                  href=${`/umbraco/section/content/workspace/document/edit/${p.contentKey}`}
                >
                  <uui-tag slot="tag" color=${this.#severityColorForScore(p.score)}>
                    ${p.score}
                  </uui-tag>
                </uui-ref-node>`
              )}
            </uui-ref-list>`}
      </uui-box>
    `;
  }

  #auditButton() {
    return html`<uui-button
        look="secondary"
        label=${this.localize.term("a11y_dash_runAudit")}
        .state=${this._running ? "waiting" : undefined}
        @click=${() => this.#runAudit()}
      ></uui-button>
      <uui-button
        look="secondary"
        label=${this.localize.term("a11y_dash_exportCsv")}
        @click=${() => this.#exportCsv()}
      ></uui-button>
      <uui-button
        look="secondary"
        label=${this.localize.term("a11y_dash_exportPdf")}
        @click=${() => this.#exportPdf()}
      ></uui-button>`;
  }

  #scoreBand(score: number): "good" | "warn" | "bad" {
    if (score >= 90) return "good";
    if (score >= 70) return "warn";
    return "bad";
  }

  #severityColorForScore(score: number): "positive" | "warning" | "danger" {
    const band = this.#scoreBand(score);
    return band === "good" ? "positive" : band === "warn" ? "warning" : "danger";
  }

  #renderTrend(trend: TrendPoint[]) {
    if (trend.length === 0) return nothing;
    return html`<uui-box headline=${this.localize.term("a11y_dash_trend")}>
      <div class="trend" role="img" aria-label=${this.localize.term("a11y_dash_trend")}>
        ${trend.map(
          (p) => html`<div class="bar-wrap">
            <div
              class="bar band-${this.#scoreBand(p.averageScore)}"
              title="${new Date(p.date).toLocaleDateString()}: ${p.averageScore}/100"
              style="height:${Math.max(2, p.averageScore)}%"
            ></div>
          </div>`
        )}
      </div>
      <div class="trend-axis">
        <span>${new Date(trend[0].date).toLocaleDateString()}</span>
        <span>${new Date(trend[trend.length - 1].date).toLocaleDateString()}</span>
      </div>
    </uui-box>`;
  }

  #countBox(titleKey: string, items: CountItem[]) {
    if (items.length === 0) return nothing;
    return html`<uui-box headline=${this.localize.term(titleKey)}>
      <div class="counts">
        ${items.map(
          (i) => html`<span class="count-chip sev-${i.key.toLowerCase()}">
            <span class="count-key">${i.key}</span>
            <span class="count-val">${i.count}</span>
          </span>`
        )}
      </div>
    </uui-box>`;
  }

  static styles = [
    css`
      :host {
        display: grid;
        gap: var(--uui-size-layout-1);
        padding: var(--uui-size-layout-1);
      }

      /* --- Summary metric tiles --- */
      .summary {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
        gap: var(--uui-size-space-4);
      }
      .metric {
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        padding: var(--uui-size-space-5) var(--uui-size-space-4);
        border: 1px solid var(--uui-color-divider);
        border-radius: var(--uui-border-radius);
        background: var(--uui-color-surface);
        text-align: center;
      }
      .metric .num {
        font-size: 2.6rem;
        font-weight: 700;
        line-height: 1.1;
      }
      .metric .label {
        margin-top: var(--uui-size-space-1);
        color: var(--uui-color-text-alt);
        font-size: 0.9rem;
      }
      .metric-score {
        color: #fff;
        border: none;
      }
      .metric-score .label {
        color: rgba(255, 255, 255, 0.9);
      }
      .band-good {
        background: var(--uui-color-positive, #2f9e44);
      }
      .band-warn {
        background: var(--uui-color-warning, #f08c00);
        color: #1b1b1b;
      }
      .band-warn .label {
        color: rgba(0, 0, 0, 0.7);
      }
      .band-bad {
        background: var(--uui-color-danger, #d63939);
      }

      /* --- Count chips --- */
      .counts {
        display: flex;
        flex-wrap: wrap;
        gap: var(--uui-size-space-3);
      }
      .count-chip {
        display: inline-flex;
        align-items: center;
        gap: var(--uui-size-space-2);
        padding: var(--uui-size-space-1) var(--uui-size-space-3);
        border: 1px solid var(--uui-color-divider);
        border-left: 4px solid var(--uui-color-border-emphasis, #b5b5b5);
        border-radius: var(--uui-border-radius);
        background: var(--uui-color-surface);
      }
      .count-chip.sev-critical,
      .count-chip.sev-serious {
        border-left-color: var(--uui-color-danger, #d63939);
      }
      .count-chip.sev-moderate {
        border-left-color: var(--uui-color-warning, #f08c00);
      }
      .count-key {
        color: var(--uui-color-text-alt);
      }
      .count-val {
        font-weight: 700;
      }

      /* --- Trend chart --- */
      .trend {
        display: flex;
        align-items: flex-end;
        gap: 3px;
        height: 140px;
        padding-top: var(--uui-size-space-2);
        border-bottom: 2px solid var(--uui-color-divider);
      }
      .bar-wrap {
        flex: 1 1 auto;
        min-width: 4px;
        height: 100%;
        display: flex;
        align-items: flex-end;
      }
      .trend .bar {
        width: 100%;
        border-radius: 3px 3px 0 0;
        transition: opacity 0.15s ease;
      }
      .trend .bar:hover {
        opacity: 0.75;
      }
      .trend-axis {
        display: flex;
        justify-content: space-between;
        margin-top: var(--uui-size-space-1);
        color: var(--uui-color-text-alt);
        font-size: 0.8rem;
      }
    `,
  ];
}

export default A11yDashboardElement;

declare global {
  interface HTMLElementTagNameMap {
    "a11y-dashboard": A11yDashboardElement;
  }
}
