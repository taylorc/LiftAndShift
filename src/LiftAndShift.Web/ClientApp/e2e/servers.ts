// Where the e2e stack started by playwright.config.ts listens. Ports differ from the normal dev
// stack (API 57679, Nuxt 3000), so e2e runs don't collide with an app you already have open.
export const API_URL = 'http://localhost:5199'
export const WEB_URL = 'http://localhost:3199'
