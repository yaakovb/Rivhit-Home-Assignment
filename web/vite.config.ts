import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// The API's address in development (launch profile "http").
const apiTarget = process.env.TIMECLOCK_API ?? 'http://localhost:5168'

export default defineConfig({
  plugins: [react()],
  server: {
    // The browser sees one origin, so the API needs no CORS in development (D-067).
    proxy: {
      '/api': { target: apiTarget, changeOrigin: false },
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
    restoreMocks: true,
  },
})
