import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

// Stands in for the link between Static Web Apps and App Service, so that the
// page and the API share an origin locally too.
const proxy = { '/api': 'http://localhost:5186' };

export default defineConfig({
  plugins: [react()],
  server: { port: 5173, strictPort: true, proxy },
  preview: { port: 4173, strictPort: true, proxy },
  test: { environment: 'jsdom' },
});
