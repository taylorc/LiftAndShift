import { defineConfig, devices } from '@playwright/test'
import { API_URL, WEB_URL } from './e2e/servers'

// The e2e run gets its own API and Nuxt dev server (see e2e/servers.ts) and its own throwaway
// Postgres database, so it never touches anyone's real data. Plain HTTP throughout means Node
// doesn't need to trust the ASP.NET Core dev cert.
// Needs a reachable Postgres server; override with E2E_DB_SERVER (e.g. a podman-run container).
const E2E_SERVER = process.env.E2E_DB_SERVER ?? 'Host=localhost;Port=5432;Username=postgres;Password=postgres'
const E2E_DATABASE = `liftandshift_e2e_${Date.now()}`

export default defineConfig({
  testDir: './e2e',
  // Nuxt dev compiles each route on its first request, so a spec's first navigation can be slow.
  timeout: 120_000,
  expect: { timeout: 15_000 },
  fullyParallel: false,
  workers: 1,
  forbidOnly: !!process.env.CI,
  reporter: [['list'], ['html', { open: 'never' }]],
  use: {
    baseURL: WEB_URL,
    trace: 'retain-on-failure'
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: [
    {
      command: 'dotnet run --project ../LiftAndShift.Web.csproj --no-launch-profile',
      url: `${API_URL}/openapi/v1.json`,
      timeout: 180_000,
      reuseExistingServer: false,
      env: {
        ASPNETCORE_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: API_URL,
        ConnectionStrings__liftandshift: `${E2E_SERVER};Database=${E2E_DATABASE}`,
        Cors__AllowedOrigins__0: WEB_URL
      }
    },
    {
      command: `npx nuxt dev --port ${new URL(WEB_URL).port}`,
      url: WEB_URL,
      timeout: 180_000,
      reuseExistingServer: false,
      env: { NUXT_PUBLIC_API_BASE: API_URL }
    }
  ]
})
