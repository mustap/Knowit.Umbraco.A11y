import {
  LitElement,
  css,
  html,
  nothing,
  customElement,
  state,
} from "@umbraco-cms/backoffice/external/lit";
import { UmbElementMixin } from "@umbraco-cms/backoffice/element-api";
import { UMB_ENTITY_CONTEXT } from "@umbraco-cms/backoffice/entity";
import { UMB_APP_LANGUAGE_CONTEXT } from "@umbraco-cms/backoffice/language";
import { client } from "../api/client.gen.js";
import { runFullPageScan } from "./full-page-scan.js";
import {
  SEVERITY_ORDER,
  type A11yFinding,
  type A11yScanResponse,
  type DomFindingInput,
} from "./types.js";

/**
 * Accessibility workspace view (FR-01). Reads the current document key + active culture from the
 * backoffice contexts, calls the content-model scan API and renders the findings grouped by
 * severity, each with its WCAG criterion, plain-language message, fix suggestion and the field it
 * belongs to (FR-04/FR-05).
 *
 * Note: the scan runs against the *saved* content. Re-run after saving to reflect edits.
 */
@customElement("a11y-workspace-view")
export class A11yWorkspaceViewElement extends UmbElementMixin(LitElement) {
  @state() private _unique?: string | null;
  @state() private _culture?: string;
  @state() private _loading = false;
  @state() private _error?: string;
  @state() private _result?: A11yScanResponse;

  @state() private _domLoading = false;
  @state() private _domError?: string;
  @state() private _domFindings?: DomFindingInput[];

  @state() private _canOverride = false;
  @state() private _showOverrideDialog = false;
  @state() private _overrideReason = "";
  @state() private _overrideSubmitting = false;
  @state() private _overrideError?: string;
  @state() private _overrideDone = false;

  constructor() {
    super();

    this.consumeContext(UMB_ENTITY_CONTEXT, (entityContext) => {
      this.observe(
        entityContext?.unique,
        (unique) => {
          this._unique = unique ?? undefined;
          void this.#scan();
          void this.#checkCanOverride();
        },
        "_a11yUnique"
      );
    });

    this.consumeContext(UMB_APP_LANGUAGE_CONTEXT, (languageContext) => {
      this.observe(
        languageContext?.appLanguageCulture,
        (culture) => {
          this._culture = culture;
          void this.#scan();
        },
        "_a11yCulture"
      );
    });
  }

  async #scan() {
    if (!this._unique) {
      return;
    }

    this._loading = true;
    this._error = undefined;

    const { data, error } = await client.get({
      url: `/umbraco/knowitumbracoa11y/api/v1/scan/${this._unique}`,
      query: this._culture ? { culture: this._culture } : undefined,
      // Required so the configured client attaches the backoffice bearer token —
      // without it the request is anonymous and the API returns 401.
      security: [{ scheme: "bearer", type: "http" }],
    });

    this._loading = false;

    if (error) {
      this._error = this.localize.term("a11y_loadError");
      // eslint-disable-next-line no-console
      console.error("[A11y] scan request failed", error);
      return;
    }

    this._result = data as A11yScanResponse;
  }

  async #runFullPage() {
    if (!this._unique) {
      return;
    }

    this._domLoading = true;
    this._domError = undefined;

    try {
      // Umbraco preview, rendered same-origin so axe can read the DOM (see full-page-scan.ts).
      const previewUrl = `/umbraco/preview?id=${this._unique}`;
      const findings = await runFullPageScan(previewUrl);
      this._domFindings = findings;

      await client.post({
        url: "/umbraco/knowitumbracoa11y/api/v1/scan/dom",
        body: {
          contentKey: this._unique,
          culture: this._culture ?? null,
          findings,
        },
        security: [{ scheme: "bearer", type: "http" }],
      });
    } catch (e) {
      this._domError = this.localize.term("a11y_fullPageError");
      // eslint-disable-next-line no-console
      console.error("[A11y] full-page scan failed", e);
    } finally {
      this._domLoading = false;
    }
  }

  async #checkCanOverride() {
    if (!this._unique) {
      return;
    }
    const { data, error } = await client.get({
      url: "/umbraco/knowitumbracoa11y/api/v1/override/can",
      security: [{ scheme: "bearer", type: "http" }],
    });
    this._canOverride = !error && data === true;
  }

  #openOverrideDialog() {
    this._overrideReason = "";
    this._overrideError = undefined;
    this._showOverrideDialog = true;
  }

  async #submitOverride() {
    if (this._overrideReason.trim().length === 0) {
      this._overrideError = this.localize.term("a11y_override_reasonRequired");
      return;
    }

    this._overrideSubmitting = true;
    this._overrideError = undefined;

    const { error } = await client.post({
      url: "/umbraco/knowitumbracoa11y/api/v1/override",
      body: { contentKey: this._unique, reason: this._overrideReason },
      security: [{ scheme: "bearer", type: "http" }],
    });

    this._overrideSubmitting = false;

    if (error) {
      this._overrideError = this.localize.term("a11y_override_error");
      return;
    }

    this._showOverrideDialog = false;
    this._overrideDone = true;
  }

  #failures(): A11yFinding[] {
    return (this._result?.findings ?? []).filter((f) => f.status === "Fail");
  }

  #manualReviews(): A11yFinding[] {
    return (this._result?.findings ?? []).filter(
      (f) => f.status === "NeedsManualReview"
    );
  }

  #severityColor(severity: string): "danger" | "warning" | "default" {
    if (severity === "Critical" || severity === "Serious") return "danger";
    if (severity === "Moderate") return "warning";
    return "default";
  }

  render() {
    if (this._loading) {
      return html`<uui-box><uui-loader></uui-loader></uui-box>`;
    }
    if (this._error) {
      return html`<uui-box><p role="alert">${this._error}</p></uui-box>`;
    }
    if (!this._result) {
      return html`<uui-box
        ><p>${this.localize.term("a11y_save_prompt")}</p></uui-box
      >`;
    }
    return html`${this.#renderScore()}${this.#renderFailures()}${this.#renderManual()}${this.#renderFullPage()}${this.#renderOverrideDialog()}`;
  }

  #renderFullPage() {
    return html`
      <uui-box headline=${this.localize.term("a11y_fullPage")}>
        <p>${this.localize.term("a11y_fullPageHint")}</p>
        <uui-button
          look="secondary"
          label=${this.localize.term("a11y_runFullPage")}
          .state=${this._domLoading ? "waiting" : undefined}
          @click=${() => this.#runFullPage()}
        ></uui-button>
        ${this._domError ? html`<p role="alert">${this._domError}</p>` : nothing}
        ${this._domFindings ? this.#renderDomFindings(this._domFindings) : nothing}
      </uui-box>
    `;
  }

  #renderDomFindings(findings: DomFindingInput[]) {
    if (findings.length === 0) {
      return html`<p>${this.localize.term("a11y_noIssues")}</p>`;
    }
    return html`${findings.map(
      (f) => html`
        <div class="finding">
          <div class="finding-head">
            <uui-tag color=${this.#severityColor(f.severity)}>${f.severity}</uui-tag>
            <a href=${f.wcagUrl} target="_blank" rel="noopener noreferrer">
              ${f.wcagCriterion
                ? html`WCAG ${f.wcagCriterion} ${f.wcagName} (${f.wcagLevel})`
                : html`${f.wcagName}`}
            </a>
          </div>
          <p class="finding-message">${f.message}</p>
          ${f.fixSuggestion
            ? html`<p class="finding-fix">${f.fixSuggestion}</p>`
            : nothing}
        </div>
      `
    )}`;
  }

  #renderScore() {
    const score = this._result?.score ?? 0;
    return html`
      <uui-box>
        <div class="score">
          <span class="score-circle band-${this.#scoreBand(score)}">${score}</span>
          <div class="score-meta">
            <strong>${this.localize.term("a11y_score")}</strong>
            <p>
              ${this.localize.term("a11y_failureCount")}:
              <span class="count-pill">${this._result?.failureCount ?? 0}</span>
            </p>
          </div>
          <uui-button
            look="secondary"
            label=${this.localize.term("a11y_rescan")}
            @click=${() => this.#scan()}
          ></uui-button>
        </div>
      </uui-box>
    `;
  }

  #scoreBand(score: number): "good" | "warn" | "bad" {
    if (score >= 90) return "good";
    if (score >= 70) return "warn";
    return "bad";
  }

  #renderFailures() {
    const failures = this.#failures();
    if (failures.length === 0) {
      return html`<uui-box headline=${this.localize.term("a11y_issues")}>
        <p>${this.localize.term("a11y_noIssues")}</p>
      </uui-box>`;
    }

    return html`
      <uui-box headline=${this.localize.term("a11y_issues")}>
        ${SEVERITY_ORDER.map((severity) => {
          const group = failures.filter((f) => f.severity === severity);
          if (group.length === 0) return nothing;
          return html`${group.map((f) => this.#renderFinding(f))}`;
        })}
        ${this.#renderOverrideEntry()}
      </uui-box>
    `;
  }

  #renderOverrideEntry() {
    if (this._overrideDone) {
      return html`<p class="override-done" role="status">
        <uui-icon name="icon-check"></uui-icon>
        ${this.localize.term("a11y_override_success")}
      </p>`;
    }
    if (!this._canOverride) {
      return nothing;
    }
    return html`
      <div class="override-entry">
        <uui-button
          look="primary"
          color="danger"
          label=${this.localize.term("a11y_override_button")}
          @click=${() => this.#openOverrideDialog()}
        ></uui-button>
      </div>
    `;
  }

  #renderOverrideDialog() {
    if (!this._showOverrideDialog) {
      return nothing;
    }
    return html`
      <uui-modal-container>
        <uui-modal-dialog>
          <uui-dialog-layout headline=${this.localize.term("a11y_override_title")}>
            <p>${this.localize.term("a11y_override_intro")}</p>
            <uui-textarea
              label=${this.localize.term("a11y_override_reasonLabel")}
              placeholder=${this.localize.term("a11y_override_reasonPlaceholder")}
              .value=${this._overrideReason}
              @input=${(e: Event) =>
                (this._overrideReason = (e.target as HTMLInputElement).value)}
            ></uui-textarea>
            ${this._overrideError
              ? html`<p role="alert" class="override-error">${this._overrideError}</p>`
              : nothing}
            <uui-button
              slot="actions"
              look="secondary"
              label=${this.localize.term("a11y_override_cancel")}
              @click=${() => (this._showOverrideDialog = false)}
            ></uui-button>
            <uui-button
              slot="actions"
              look="primary"
              color="danger"
              label=${this.localize.term("a11y_override_submit")}
              .state=${this._overrideSubmitting ? "waiting" : undefined}
              @click=${() => this.#submitOverride()}
            ></uui-button>
          </uui-dialog-layout>
        </uui-modal-dialog>
      </uui-modal-container>
    `;
  }

  #renderManual() {
    const manual = this.#manualReviews();
    if (manual.length === 0) return nothing;
    return html`
      <uui-box headline=${this.localize.term("a11y_manualReview")}>
        <p>${this.localize.term("a11y_manualReviewHint")}</p>
        ${manual.map((f) => this.#renderFinding(f))}
      </uui-box>
    `;
  }

  #renderFinding(f: A11yFinding) {
    return html`
      <div class="finding sev-${f.severity.toLowerCase()}">
        <div class="finding-head">
          <uui-tag color=${this.#severityColor(f.severity)}>${f.severity}</uui-tag>
          <a href=${f.wcagUrl} target="_blank" rel="noopener noreferrer">
            WCAG ${f.wcagCriterion} ${f.wcagName} (${f.wcagLevel})
          </a>
        </div>
        <p class="finding-message">${f.message}</p>
        ${f.fixSuggestion
          ? html`<p class="finding-fix">
              <strong>${this.localize.term("a11y_fix")}:</strong> ${f.fixSuggestion}
            </p>`
          : nothing}
        ${f.fieldAlias
          ? html`<p class="finding-field">
              ${this.localize.term("a11y_field")}: <code>${f.fieldAlias}</code>
            </p>`
          : nothing}
      </div>
    `;
  }

  static styles = [
    css`
      :host {
        display: grid;
        gap: var(--uui-size-layout-1);
        padding: var(--uui-size-layout-1);
      }

      /* --- Score --- */
      .score {
        display: flex;
        align-items: center;
        gap: var(--uui-size-space-5);
      }
      .score-circle {
        display: inline-flex;
        align-items: center;
        justify-content: center;
        width: 76px;
        height: 76px;
        border-radius: 50%;
        font-size: 1.9rem;
        font-weight: 700;
        color: #fff;
        flex: 0 0 auto;
        box-shadow: var(--uui-shadow-depth-1);
      }
      .band-good {
        background: var(--uui-color-positive, #2f9e44);
      }
      .band-warn {
        background: var(--uui-color-warning, #f08c00);
        color: #1b1b1b;
      }
      .band-bad {
        background: var(--uui-color-danger, #d63939);
      }
      .score-meta strong {
        font-size: 1.05rem;
      }
      .score-meta p {
        margin: var(--uui-size-space-1) 0 0;
        color: var(--uui-color-text-alt);
      }
      .count-pill {
        display: inline-block;
        min-width: 1.4em;
        padding: 0 var(--uui-size-space-2);
        border-radius: 10px;
        background: var(--uui-color-surface-alt);
        text-align: center;
        font-weight: 700;
        color: var(--uui-color-text);
      }
      .score uui-button {
        margin-left: auto;
      }

      /* --- Findings --- */
      .finding {
        border: 1px solid var(--uui-color-divider);
        border-left: 4px solid var(--uui-color-border);
        border-radius: var(--uui-border-radius);
        padding: var(--uui-size-space-4);
        margin-top: var(--uui-size-space-4);
        background: var(--uui-color-surface);
      }
      .finding.sev-critical,
      .finding.sev-serious {
        border-left-color: var(--uui-color-danger, #d63939);
      }
      .finding.sev-moderate {
        border-left-color: var(--uui-color-warning, #f08c00);
      }
      .finding.sev-minor,
      .finding.sev-info {
        border-left-color: var(--uui-color-border-emphasis, #b5b5b5);
      }
      .finding-head {
        display: flex;
        align-items: center;
        gap: var(--uui-size-space-3);
        flex-wrap: wrap;
      }
      .finding-head a {
        color: var(--uui-color-interactive);
        font-weight: 600;
        text-decoration: none;
      }
      .finding-head a:hover {
        text-decoration: underline;
      }
      .finding-message {
        margin: var(--uui-size-space-3) 0 0;
      }
      .finding-fix,
      .finding-field {
        margin: var(--uui-size-space-2) 0 0;
        color: var(--uui-color-text-alt);
        font-size: 0.92rem;
      }
      .finding-field code {
        background: var(--uui-color-surface-alt);
        padding: 0 var(--uui-size-space-1);
        border-radius: 3px;
      }

      /* --- Override --- */
      .override-entry {
        margin-top: var(--uui-size-space-4);
        border-top: 1px solid var(--uui-color-divider);
        padding-top: var(--uui-size-space-4);
      }
      .override-done {
        display: flex;
        align-items: center;
        gap: var(--uui-size-space-2);
        margin-top: var(--uui-size-space-4);
        color: var(--uui-color-positive);
        font-weight: 600;
      }
      .override-error {
        color: var(--uui-color-danger);
      }
    `,
  ];
}

export default A11yWorkspaceViewElement;

declare global {
  interface HTMLElementTagNameMap {
    "a11y-workspace-view": A11yWorkspaceViewElement;
  }
}
