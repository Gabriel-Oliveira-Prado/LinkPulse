import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': {
        target: process.env.SERVICES__SERVER__HTTP__0 || process.env.SERVICES__SERVER__HTTPS__0 || process.env.SERVER_HTTPS || process.env.SERVER_HTTP || 'http://localhost:5000',
        changeOrigin: true
      },
      '/r': {
        target: process.env.SERVICES__SERVER__HTTP__0 || process.env.SERVICES__SERVER__HTTPS__0 || process.env.SERVER_HTTPS || process.env.SERVER_HTTP || 'http://localhost:5000',
        changeOrigin: true
      }
    }
  }
});