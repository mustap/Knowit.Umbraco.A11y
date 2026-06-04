export const manifests: Array<UmbExtensionManifest> = [
  {
    name: "A11y Dashboard",
    alias: "Knowit.Umbraco.A11y.Dashboard",
    type: "dashboard",
    js: () => import("./dashboard.element.js"),
    weight: 100,
    meta: {
      label: "Accessibility",
      pathname: "accessibility",
    },
    conditions: [
      {
        alias: "Umb.Condition.SectionAlias",
        match: "Umb.Section.Content",
      },
    ],
  },
  {
    name: "A11y Rules Dashboard",
    alias: "Knowit.Umbraco.A11y.RulesDashboard",
    type: "dashboard",
    js: () => import("./rules.element.js"),
    weight: 90,
    meta: {
      label: "Accessibility rules",
      pathname: "accessibility-rules",
    },
    conditions: [
      {
        alias: "Umb.Condition.SectionAlias",
        match: "Umb.Section.Content",
      },
    ],
  },
];
