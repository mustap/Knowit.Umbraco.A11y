export const manifests: Array<UmbExtensionManifest> = [
  {
    name: "A11y Entrypoint",
    alias: "Knowit.Umbraco.A11y.Entrypoint",
    type: "backofficeEntryPoint",
    js: () => import("./entrypoint.js"),
  },
];
