/// <reference types="vitest/config" />
import { defineConfig } from "vite";
import { configDefaults } from "vitest/config";

export default defineConfig({
  test: {
    projects: [
      {
        // Pure logic. Stays on node: it is fast.
        extends: true,
        test: {
          name: "unit",
          environment: "node",
          include: ["src/**/*.test.ts"],
          exclude: [...configDefaults.exclude, "src/**/*.element.test.ts"],
        },
      },
      {
        // Lit elements, rendered into happy-dom. The backoffice packages ship directory imports
        // that node's ESM loader refuses, so they are inlined (transformed by vite) here.
        extends: true,
        test: {
          name: "component",
          environment: "happy-dom",
          include: ["src/**/*.element.test.ts"],
          setupFiles: ["src/test/component-setup.ts"],
          server: { deps: { inline: [/@umbraco/] } },
        },
      },
    ],
  },
  build: {
    lib: {
      entry: "src/bundle.manifests.ts",
      formats: ["es"],
      fileName: "package-telemetry",
    },
    outDir: "../wwwroot/App_Plugins/PackageTelemetry",
    emptyOutDir: true,
    sourcemap: true,
    rollupOptions: {
      external: [/^@umbraco/],
    },
  },
  base: "/App_Plugins/PackageTelemetry/",
});
