// @vitest-environment nuxt
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises } from '@vue/test-utils'
import { mockNuxtImport, mountSuspended } from '@nuxt/test-utils/runtime'
import type { Lift, WarmUpSet } from '~/types'
import WarmUpPanel from './WarmUpPanel.vue'

const apiMock = vi.hoisted(() => vi.fn())
mockNuxtImport('useApi', () => () => apiMock)
mockNuxtImport('useIdentityStore', () => () => ({ familyMemberId: 7 }))

const lift = (name: Lift['name'], usesPlates = true): Lift => ({
  id: 1,
  name,
  openingWeightKg: 20,
  incrementKg: 5,
  workSetCount: 3,
  usesPlates
})

const squatSets: WarmUpSet[] = [
  { weightKg: 20, reps: 5, sets: 2, platesPerSide: [] },
  { weightKg: 45, reps: 5, sets: 1, platesPerSide: [10, 2.5] },
  { weightKg: 125, reps: 1, sets: 1, platesPerSide: [25, 25, 2.5] }
]

const mountPanel = (l: Lift, extra: Record<string, unknown> = {}) =>
  mountSuspended(WarmUpPanel, { props: { lift: l, workWeightKg: 140, ...extra } })

describe('WarmUpPanel', () => {
  beforeEach(() => {
    apiMock.mockReset()
    apiMock.mockResolvedValue(squatSets)
  })

  it('shows load, reps, sets and plates per side for each set, then the work sets', async () => {
    const wrapper = await mountPanel(lift('Squat'))
    await flushPromises()

    const text = wrapper.text()
    expect(text).toContain('20kg')
    expect(text).toContain('× 5 × 2')
    expect(text).toContain('empty bar')
    expect(text).toContain('10 + 2.5 / side')
    expect(text).toContain('25 + 25 + 2.5 / side')
    expect(text).toContain('140kg')
    expect(apiMock).toHaveBeenCalledWith('/FamilyMembers/7/WorkWeights/Squat/WarmUp', {
      query: { extraSteps: 0 }
    })
  })

  it('shows no plates for a lift that does not use them', async () => {
    const wrapper = await mountPanel(lift('LatPulldown', false))
    await flushPromises()

    expect(wrapper.text()).not.toContain('side')
    expect(wrapper.text()).not.toContain('empty bar')
  })

  it('hides the Work sets row when told the work weight is shown elsewhere', async () => {
    const wrapper = await mountPanel(lift('Squat'), { showWorkSets: false })
    await flushPromises()

    expect(wrapper.text()).not.toContain('Work sets')
    expect(wrapper.text()).toContain('125kg')
  })

  it('shows every set on one line each, plates included, in compact mode', async () => {
    const wrapper = await mountPanel(lift('Squat'), { compact: true, showWorkSets: false })
    await flushPromises()

    // Vue drops the whitespace between elements, so compare each row's cells rather than its text.
    const rows = wrapper
      .findAll('li')
      .map((li) => Array.from(li.element.children).map((c) => c.textContent?.replace(/\s+/g, ' ').trim()))
    expect(rows).toEqual([
      ['Set 1', 'empty bar', '20kg × 5 × 2'],
      ['Set 2', '10 + 2.5 / side', '45kg × 5'],
      ['Set 3', '25 + 25 + 2.5 / side', '125kg × 1']
    ])
  })

  it('says so when there is nothing to warm up to', async () => {
    apiMock.mockResolvedValue([])
    const wrapper = await mountPanel(lift('Squat'), { workWeightKg: 20 })
    await flushPromises()

    expect(wrapper.text()).toContain('No warm-up sets for this weight')
  })

  it('shows a message instead of throwing when the ladder cannot be loaded', async () => {
    apiMock.mockRejectedValue(new Error('network'))
    const wrapper = await mountPanel(lift('Squat'))
    await flushPromises()

    expect(wrapper.text()).toContain("Couldn't load the warm-up")
  })

  it('adds up to two extra steps on Squat, then hides the control', async () => {
    const wrapper = await mountPanel(lift('Squat'))
    await flushPromises()

    const addStep = () => wrapper.findAll('button').find((b) => b.text() === 'Add step')

    await addStep()!.trigger('click')
    await flushPromises()
    expect(apiMock).toHaveBeenLastCalledWith('/FamilyMembers/7/WorkWeights/Squat/WarmUp', {
      query: { extraSteps: 1 }
    })

    await addStep()!.trigger('click')
    await flushPromises()
    expect(apiMock).toHaveBeenLastCalledWith('/FamilyMembers/7/WorkWeights/Squat/WarmUp', {
      query: { extraSteps: 2 }
    })
    expect(addStep()).toBeUndefined()
  })

  it('keeps the Add step control when adding a step fails', async () => {
    const wrapper = await mountPanel(lift('Squat'))
    await flushPromises()
    const addStep = () => wrapper.findAll('button').find((b) => b.text() === 'Add step')

    apiMock.mockRejectedValueOnce(new Error('network'))
    await addStep()!.trigger('click')
    await flushPromises()
    expect(wrapper.text()).toContain("Couldn't add a step")

    // The failed step wasn't counted, so the next attempt still asks for exactly one extra step.
    apiMock.mockResolvedValue(squatSets)
    await addStep()!.trigger('click')
    await flushPromises()
    expect(apiMock).toHaveBeenLastCalledWith('/FamilyMembers/7/WorkWeights/Squat/WarmUp', {
      query: { extraSteps: 1 }
    })
  })

  it.each(['BenchPress', 'Press', 'Row', 'LatPulldown'] as const)(
    'does not offer extra steps for %s',
    async (name) => {
      const wrapper = await mountPanel(lift(name))
      await flushPromises()

      expect(wrapper.findAll('button')).toHaveLength(0)
    }
  )

  it('offers extra steps on Deadlift', async () => {
    const wrapper = await mountPanel(lift('Deadlift'))
    await flushPromises()

    expect(wrapper.findAll('button').some((b) => b.text() === 'Add step')).toBe(true)
  })
})
