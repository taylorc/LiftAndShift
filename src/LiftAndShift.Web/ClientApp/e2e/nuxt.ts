import type { Page } from '@playwright/test'

/**
 * Navigates and waits for Nuxt to finish hydrating. Pages are server-rendered, so buttons are visible
 * (and clickable as far as Playwright can tell) before Vue has attached their click handlers - a click
 * that lands in that window does nothing.
 */
export async function gotoHydrated(page: Page, path: string) {
  await page.goto(path)
  await page.waitForFunction(() => {
    const root = document.querySelector('#__nuxt') as
      (Element & { __vue_app__?: { $nuxt?: { isHydrating?: boolean } } }) | null
    return root?.__vue_app__?.$nuxt?.isHydrating === false
  })
}
