import { defineConfig } from "vite";
import vue from "@vitejs/plugin-vue";
import { resolve } from "node:path";

export default defineConfig({
  plugins: [vue()],
  build: {
    outDir: resolve(import.meta.dirname, "../wwwroot"),
    emptyOutDir: true
  },
  server: {
    proxy: {
      "/api": {
        target: "https://localhost:7021",
        secure: false
      }
    }
  }
});
