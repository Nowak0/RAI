import { defineConfig, devices } from '@playwright/test';

const E2E_API_PORT = 5181;
const E2E_WEB_PORT = 5174;
const E2E_WEB_URL = `http://localhost:${E2E_WEB_PORT}`;
const E2E_API_URL = `http://localhost:${E2E_API_PORT}`;

export default defineConfig({
  testDir: './e2e',
  timeout: 60_000,
  expect: { timeout: 15_000 },
  fullyParallel: false,
  workers: 1,
  retries: process.env.CI ? 1 : 0,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: E2E_WEB_URL,
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
    locale: 'pl-PL',
    timezoneId: 'Europe/Warsaw',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    {
      command: 'npm run serve:remote',
      cwd: '../transit-remote-vue',
      url: 'http://localhost:5001/remoteEntry.js',
      reuseExistingServer: !process.env.CI,
      timeout: 120_000,
    },
    {
      command: 'dotnet run --no-launch-profile',
      cwd: '../TransitRadar.Api',
      url: `${E2E_API_URL}/swagger/v1/swagger.json`,
      reuseExistingServer: !process.env.CI,
      timeout: 180_000,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: E2E_API_URL,
        JwtAuthentication__Key: 'e2e_playwright_sekretny_klucz_jwt_min_32_bajty!',
        ConnectionStrings__TransitRadar: 'Data Source=transitradar-e2e.db',
        Cors__AllowedOrigins__0: E2E_WEB_URL,
      },
    },
    {
      command: `npx vite --port ${E2E_WEB_PORT} --strictPort`,
      url: E2E_WEB_URL,
      reuseExistingServer: !process.env.CI,
      timeout: 60_000,
      env: {
        VITE_API_URL: E2E_API_URL,
      },
    },
  ],
});
