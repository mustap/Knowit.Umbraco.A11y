import {
  LitElement,
  css,
  html,
  customElement,
  state,
} from "@umbraco-cms/backoffice/external/lit";
import { UmbElementMixin } from "@umbraco-cms/backoffice/element-api";
import { client } from "../api/client.gen.js";

interface RuleInfo {
  ruleId: string;
  title: string;
  wcagCriterion: string;
  wcagName: string;
  wcagLevel: string;
  wcagUrl: string;
  defaultSeverity: string;
  effectiveSeverity: string;
  enabled: boolean;
  isAutomatable: boolean;
}

/**
 * Read-only reference of every rule, its WCAG mapping and current configuration (FR-11).
 * Runtime changes are made in the "A11y" appSettings section; this view shows the effective state.
 */
@customElement("a11y-rules-dashboard")
export class A11yRulesDashboardElement extends UmbElementMixin(LitElement) {
  @state() private _rules?: RuleInfo[];

  override connectedCallback() {
    super.connectedCallback();
    void this.#load();
  }

  async #load() {
    const { data, error } = await client.get({
      url: "/umbraco/knowitumbracoa11y/api/v1/rules",
      security: [{ scheme: "bearer", type: "http" }],
    });
    if (!error) {
      this._rules = data as RuleInfo[];
    }
  }

  render() {
    if (!this._rules) {
      return html`<uui-box><uui-loader></uui-loader></uui-box>`;
    }
    return html`
      <uui-box headline=${this.localize.term("a11y_rules_title")}>
        <p>${this.localize.term("a11y_rules_intro")}</p>
        <uui-table>
          <uui-table-head>
            <uui-table-head-cell>WCAG</uui-table-head-cell>
            <uui-table-head-cell>${this.localize.term("a11y_rules_rule")}</uui-table-head-cell>
            <uui-table-head-cell>${this.localize.term("a11y_rules_severity")}</uui-table-head-cell>
            <uui-table-head-cell>${this.localize.term("a11y_rules_type")}</uui-table-head-cell>
            <uui-table-head-cell>${this.localize.term("a11y_rules_enabled")}</uui-table-head-cell>
          </uui-table-head>
          ${this._rules.map(
            (r) => html`<uui-table-row>
              <uui-table-cell>
                <a href=${r.wcagUrl} target="_blank" rel="noopener noreferrer"
                  >${r.wcagCriterion} (${r.wcagLevel})</a
                >
              </uui-table-cell>
              <uui-table-cell>
                ${r.title}<br /><small><code>${r.ruleId}</code></small>
              </uui-table-cell>
              <uui-table-cell>
                ${r.effectiveSeverity}
                ${r.effectiveSeverity !== r.defaultSeverity
                  ? html`<small> (default ${r.defaultSeverity})</small>`
                  : ""}
              </uui-table-cell>
              <uui-table-cell>
                ${r.isAutomatable
                  ? this.localize.term("a11y_rules_auto")
                  : this.localize.term("a11y_rules_manual")}
              </uui-table-cell>
              <uui-table-cell>
                <uui-icon
                  name=${r.enabled ? "icon-check" : "icon-wrong"}
                  label=${r.enabled
                    ? this.localize.term("a11y_rules_enabled")
                    : this.localize.term("a11y_rules_disabled")}
                ></uui-icon>
              </uui-table-cell>
            </uui-table-row>`
          )}
        </uui-table>
      </uui-box>
    `;
  }

  static styles = [
    css`
      :host {
        display: block;
        padding: var(--uui-size-layout-1);
      }
      uui-table-head-cell {
        font-weight: 700;
        text-transform: uppercase;
        font-size: 0.78rem;
        letter-spacing: 0.03em;
        color: var(--uui-color-text-alt);
      }
      uui-table-row:nth-of-type(even) {
        background: var(--uui-color-surface-alt);
      }
      uui-table-cell {
        vertical-align: middle;
      }
      uui-table-cell a {
        color: var(--uui-color-interactive);
        font-weight: 600;
        text-decoration: none;
        white-space: nowrap;
      }
      uui-table-cell a:hover {
        text-decoration: underline;
      }
      code {
        background: var(--uui-color-surface-alt);
        padding: 0 var(--uui-size-space-1);
        border-radius: 3px;
        font-size: 0.85em;
        color: var(--uui-color-text-alt);
      }
      small {
        color: var(--uui-color-text-alt);
      }
    `,
  ];
}

export default A11yRulesDashboardElement;

declare global {
  interface HTMLElementTagNameMap {
    "a11y-rules-dashboard": A11yRulesDashboardElement;
  }
}
