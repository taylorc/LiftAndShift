import { expect, test, type APIRequestContext, type Page } from '@playwright/test'
import { gotoHydrated } from './nuxt'
import { API_URL } from './servers'

type BodyMetric = { id: number; recordedOn: string; bodyWeightKg: number }

// Each test gets its own Family Member, so tests don't see each other's entries.
async function createFamilyMember(request: APIRequestContext, name: string, pin: string) {
  const response = await request.post(`${API_URL}/FamilyMembers`, { data: { name, pin } })
  expect(response.ok()).toBeTruthy()
  return ((await response.json()) as { id: number }).id
}

// Goes through the real PIN screen rather than forging the identity cookie.
async function selectFamilyMember(page: Page, name: string, pin: string) {
  await gotoHydrated(page, '/')
  await page.getByRole('button', { name: new RegExp(name) }).click()
  await page.getByLabel(`Enter ${name}'s PIN`).fill(pin)
  await page.getByRole('button', { name: 'Continue' }).click()
  await expect(page.getByText('This is you')).toBeVisible()
}

async function logBodyWeight(page: Page, recordedOn: string, bodyWeightKg: string) {
  const logForm = page.locator('form').first()
  await logForm.getByLabel('Date').fill(recordedOn)
  await logForm.getByLabel('Bodyweight (kg)').fill(bodyWeightKg)
  await logForm.getByRole('button', { name: 'Log' }).click()
  await expect(entryShowing(page, bodyWeightKg)).toBeVisible()
}

// The row whose weight reads exactly e.g. "85.2kg". Matched on the weight element, not the row's
// text: Vue drops the whitespace between elements, so the row reads "Oct 12, 202670kg".
function entryShowing(page: Page, bodyWeightKg: string) {
  return page
    .getByRole('listitem')
    .filter({ has: page.getByText(`${bodyWeightKg}kg`, { exact: true }) })
}

async function listBodyMetrics(request: APIRequestContext, familyMemberId: number) {
  const response = await request.get(`${API_URL}/FamilyMembers/${familyMemberId}/BodyMetrics`)
  return ((await response.json()) as { items: BodyMetric[] }).items
}

test.describe('Correcting a bodyweight entry', () => {
  test('Save replaces the entry’s date and weight', async ({ page, request }) => {
    const name = `Edit${Date.now()}`
    const familyMemberId = await createFamilyMember(request, name, '4321')
    await selectFamilyMember(page, name, '4321')

    await gotoHydrated(page, '/body-weight')
    await logBodyWeight(page, '2026-10-12', '852')

    // Each test logs exactly one entry. Hold the row itself, not its text: in edit mode the weight
    // moves into an input, so a text-based locator would lose the row.
    const entry = page.getByRole('listitem')
    await expect(entry).toHaveCount(1)
    await entry.getByRole('button', { name: /^Edit entry for/ }).click()
    await entry.getByLabel('Date').fill('2026-10-11')
    await entry.getByLabel('Bodyweight (kg)').fill('85.2')
    await entry.getByRole('button', { name: 'Save' }).click()

    await expect(entryShowing(page, '85.2')).toBeVisible()
    await expect(entryShowing(page, '852')).toHaveCount(0)
    await expect(page.getByRole('button', { name: 'Save' })).toHaveCount(0)

    const stored = await listBodyMetrics(request, familyMemberId)
    expect(stored).toHaveLength(1)
    expect(stored[0]).toMatchObject({ recordedOn: '2026-10-11', bodyWeightKg: 85.2 })
  })

  test('Cancel leaves the entry unchanged', async ({ page, request }) => {
    const name = `Cancel${Date.now()}`
    const familyMemberId = await createFamilyMember(request, name, '8765')
    await selectFamilyMember(page, name, '8765')

    await gotoHydrated(page, '/body-weight')
    await logBodyWeight(page, '2026-10-12', '70')

    const entry = page.getByRole('listitem')
    await expect(entry).toHaveCount(1)
    await entry.getByRole('button', { name: /^Edit entry for/ }).click()
    await entry.getByLabel('Bodyweight (kg)').fill('99')
    await entry.getByRole('button', { name: 'Cancel' }).click()

    await expect(entryShowing(page, '70')).toBeVisible()
    await expect(entryShowing(page, '99')).toHaveCount(0)

    const stored = await listBodyMetrics(request, familyMemberId)
    expect(stored).toEqual([
      expect.objectContaining({ recordedOn: '2026-10-12', bodyWeightKg: 70 })
    ])
  })
})
