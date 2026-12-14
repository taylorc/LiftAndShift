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

const mountPanel = (l: Lift) =>
  mountSuspended(WarmUpPanel, { props: { lift: l, workWeightKg: 140 } })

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
