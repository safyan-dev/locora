import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// All backend traffic goes through the API Gateway, so no dev proxy is configured.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
  },
})
