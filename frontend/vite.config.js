import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// In Docker, nginx sends /api and /hubs to the API. The dev server does the same here, so the code can use
// relative URLs everywhere and needs neither CORS nor a separate base URL per environment.
const api = 'http://localhost:5080';

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': api,
      '/hubs': { target: api, ws: true },
    },
  },
});
