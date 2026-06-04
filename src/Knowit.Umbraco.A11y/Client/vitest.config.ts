import { defineConfig } from "vitest/config";

export default defineConfig({
  test: {
    // jsdom gives the components a DOM to render into so axe-core can inspect them.
    environment: "jsdom",
    include: ["src/**/*.test.ts"],
  },
});
