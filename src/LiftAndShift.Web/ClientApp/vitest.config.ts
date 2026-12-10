import { configDefaults } from 'vitest/config'
import { defineVitestConfig } from '@nuxt/test-utils/config'

export default defineVitestConfig({
  test: {
    environment: 'happy-dom',
    // e2e/ holds Playwright specs, run by `npm run test:e2e`, not Vitest.
    exclude: [...configDefaults.exclude, 'e2e/**']
  }
})
