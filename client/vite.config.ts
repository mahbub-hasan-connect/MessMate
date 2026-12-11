import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// During development, calls to /api go to the ASP.NET Core API (http profile, port 5161).
// Same origin for the browser, so the API needs no CORS setup.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5161',
    },
  },
})
