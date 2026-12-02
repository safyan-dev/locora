import { join } from 'node:path'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

/**
 * Builds the Vite config shared by every Locora app.
 *
 * `appRoot` is the app directory; the workspace alias map and the gateway dev proxy are
 * identical across apps, so only the port differs.
 */
export function createAppViteConfig({ appRoot, port }) {
  const workspace = join(appRoot, '..', '..')

  const alias = {
    '@': join(appRoot, 'src'),
    '@locora/ui': join(workspace, 'packages/ui/src/index.ts'),
    '@locora/api-client': join(workspace, 'packages/api-client/src/index.ts'),
    '@locora/auth': join(workspace, 'packages/auth/src/index.ts'),
    '@locora/types': join(workspace, 'packages/types/src/index.ts'),
    '@locora/utils': join(workspace, 'packages/utils/src/index.ts'),
    '@locora/forms': join(workspace, 'packages/forms/src/index.tsx'),
  }

  const gateway = process.env.VITE_GATEWAY_TARGET ?? 'http://localhost:5020'

  return defineConfig({
    plugins: [react(), tailwindcss()],
    resolve: { alias },
    server: {
      port,
      strictPort: true,
      // Proxy to the gateway so browser calls are same-origin and the gateway's CORS
      // allow-list never blocks a second dev server.
      proxy: {
        '/api': { target: gateway, changeOrigin: true },
        '/health': { target: gateway, changeOrigin: true },
      },
    },
  })
}
