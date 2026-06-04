export const manifests: Array<UmbExtensionManifest> = [
  {
    type: "localization",
    alias: "Knowit.Umbraco.A11y.Lang.EnUS",
    name: "A11y English (US)",
    meta: { culture: "en-us" },
    js: () => import("./en.js"),
  },
  {
    type: "localization",
    alias: "Knowit.Umbraco.A11y.Lang.DaDK",
    name: "A11y Dansk",
    meta: { culture: "da-dk" },
    js: () => import("./da-dk.js"),
  },
];
