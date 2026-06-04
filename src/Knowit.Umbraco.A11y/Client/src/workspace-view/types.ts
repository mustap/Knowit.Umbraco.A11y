// Mirrors the server ScanResponse / FindingResponse DTOs. Hand-written for now; once the test
// site is running, `npm run generate-client` produces a typed SDK from the OpenAPI spec and these
// can be replaced with the generated types.

export interface A11yFinding {
  ruleId: string;
  wcagCriterion: string;
  wcagName: string;
  wcagLevel: string;
  wcagUrl: string;
  severity: string;
  status: string;
  fieldAlias?: string | null;
  element?: string | null;
  message: string;
  fixSuggestion?: string | null;
  deepLinkPath?: string | null;
}

export interface A11yScanResponse {
  contentKey: string;
  culture: string;
  scanType: string;
  score: number;
  failureCount: number;
  findings: A11yFinding[];
}

// Normalised axe-core violation posted to /scan/dom (mirrors server DomFindingInput).
export interface DomFindingInput {
  ruleId: string;
  wcagCriterion: string;
  wcagName: string;
  wcagLevel: string;
  wcagUrl: string;
  severity: string;
  message: string;
  element?: string | null;
  fixSuggestion?: string | null;
}

export const SEVERITY_ORDER = [
  "Critical",
  "Serious",
  "Moderate",
  "Minor",
  "Info",
] as const;
