import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';

// Stands in for the link between Static Web Apps and App Service, so that the
// page and the API share an origin locally too.
const proxy = { '/api': 'http://localhost:5186' };

export default defineConfig({
  plugins: [react()],
  server: { port: 5173, strictPort: true, proxy },
  preview: { port: 4173, strictPort: true, proxy },
  test: {
    environment: 'jsdom',
    coverage: {
      include: ['src/**/*.{ts,tsx}'],
      reportOnFailure: true,
      // main.tsx only mounts the app, and testApi.ts is part of the tests.
      exclude: ['src/**/*.test.{ts,tsx}', 'src/testApi.ts', 'src/main.tsx'],
      // coverage.txt is what CI puts on the run's page.
      reporter: [
        ['text', { skipFull: false }],
        ['text', { file: 'coverage.txt', skipFull: false }],
        'html',
      ],
    },
  },
});
