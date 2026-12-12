import { nxE2EPreset } from '@nx/cypress/plugins/cypress-preset';

import { defineConfig } from 'cypress';

/**
 * Smoke tests for the main user flows. They run against a local stack:
 * Postgres + backend on :5000 (DEFAULT_ADMIN_PASSWORD must match adminPassword) and `nx serve frontend`.
 * Override credentials with CYPRESS_adminEmail / CYPRESS_adminPassword.
 */
export default defineConfig({
  e2e: {
    ...nxE2EPreset(__filename, {
      cypressDir: 'src',
      webServerCommands: {
        default: 'nx run frontend:serve:development',
        production: 'nx run frontend:serve:production',
      },
      ciWebServerCommand: 'nx run frontend:serve-static',
    }),
    baseUrl: 'http://localhost:4200',
    viewportWidth: 1366,
    viewportHeight: 900,
    env: {
      adminEmail: 'admin@example.com',
      adminPassword: 'Admin123!',
    },
  },
});
