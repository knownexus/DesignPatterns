import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    port: 3000,
    proxy: {
      // Forward all /api requests to the C# backend during development
      '/api': {
        target: 'http://localhost:5000',
        changeOrigin: true,
      },
    },
  },
  build: {
    // Output into the Web project's wwwroot so dotnet publish includes it
    outDir: '../src/DesignPatterns.Web/wwwroot',
    emptyOutDir: true,
  },
})
