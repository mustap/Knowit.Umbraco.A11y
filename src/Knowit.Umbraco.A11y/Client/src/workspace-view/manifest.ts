import { UMB_WORKSPACE_CONDITION_ALIAS } from "@umbraco-cms/backoffice/workspace";

export const manifests: Array<UmbExtensionManifest> = [
  {
    type: "workspaceView",
    name: "A11y Workspace View",
    alias: "Knowit.Umbraco.A11y.WorkspaceView",
    element: () => import("./workspace-view.element.js"),
    weight: 90,
    meta: {
      label: "#a11y_viewLabel",
      pathname: "accessibility",
      icon: "icon-eye",
    },
    conditions: [
      {
        alias: UMB_WORKSPACE_CONDITION_ALIAS,
        match: "Umb.Workspace.Document",
      },
    ],
  },
];
