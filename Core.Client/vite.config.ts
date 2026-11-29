import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import path from 'path';
import dynamicImport from 'vite-plugin-dynamic-import'

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [react(), dynamicImport()],
  assetsInclude: ['**/*.md'],
  resolve: {
    alias: {
      '@': path.join(__dirname, 'src'),
    },
  },
  server: {
    // Fixed port: Core.Api's SpaProxy redirects the browser here (SpaProxyServerUrl in Core.Api.csproj).
    port: 5273,
    strictPort: true,
    proxy: {
      // Proxied (same-origin from the browser's point of view) rather than
      // called directly cross-origin — the backend's refresh-token cookie is
      // SameSite=Strict (intentional for the real deployment, where the
      // frontend and API share a registrable domain), which a direct
      // cross-scheme dev call can never satisfy. Going through this proxy
      // makes every request look same-origin locally too.
      '/api': {
        target: 'https://localhost:7125',
        changeOrigin: true,
        secure: false, // self-signed local dev cert
        ws: true, // SignalR hub negotiation/upgrade
      },
      // Static media the backend serves directly (not under /api) when
      // FileStorage:Provider=Local — avatars, AppIntegration icons. Without
      // this, an <img src="/uploads/..."> request hits Vite's own dev server
      // instead of the backend and 404s. Cloudflare-backed URLs (Phase 11)
      // are absolute and never go through this proxy at all.
      '/uploads': {
        target: 'https://localhost:7125',
        changeOrigin: true,
        secure: false, // self-signed local dev cert
      }
    }
  },
  build: {
    outDir: 'build',
    commonjsOptions: {
      transformMixedEsModules: true,
    },
  }
})
