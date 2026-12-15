// @vitest-environment nuxt
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises } from '@vue/test-utils'
import { mockNuxtImport, mountSuspended } from '@nuxt/test-utils/runtime'
import type { Lift } from '~/types'
import RampPanel from './RampPanel.vue'

const apiMock = vi.hoisted(() => vi.fn())
mockNuxtImport('useApi', () => () => apiMock)
mockNuxtImport('useIdentityStore', () => () => ({ familyMemberId: 7 }))

const lift = (name: Lift['name'], opening: number, increment: number, usesPlates = true): Lift => ({
  id: 1,
  name,
  openingWeightKg: opening,
  incrementKg: increment,
  workSetCount: 3,
  usesPlates
})

const squat = lift('Squat', 20, 5)

const rampSet = (setNumber: number, weightKg: number, platesPerSide: number[]) => ({
  setNumber,
  weightKg,
  platesPerSide
})

const mountPanel = (l: Lift) => mountSuspended(RampPanel, { props: { lift: l } })
const click = (wrapper: Awaited<ReturnType<typeof mountPanel>>, text: string) =>
  wrapper.findAll('button').find((b) => b.text().includes(text))!.trigger('click')

describe('RampPanel', () => {
  beforeEach(() => {
    apiMock.mockReset()
  })

  it('shows the set weight and, once loaded, the plates to put on each side', async () => {
    apiMock.mockResolvedValue(rampSet(1, 20, []))

    const wrapper = await mountPanel(squat)
    expect(wrapper.text()).toContain('20kg') // straight away, before the plates arrive
    await flushPromises()

    expect(apiMock).toHaveBeenCalledWith('/Lifts/Squat/Ramp/1')
    expect(wrapper.text()).toContain('empty bar')
  })

  it('fetches the plates again for each next set', async () => {
    apiMock.mockImplementation(async (url: string) =>
      url.endsWith('/1') ? rampSet(1, 20, []) : rampSet(2, 25, [2.5])
    )
    const wrapper = await mountPanel(squat)
    await flushPromises()

    await click(wrapper, 'next set')
    await flushPromises()

    expect(apiMock).toHaveBeenCalledWith('/Lifts/Squat/Ramp/2')
    expect(wrapper.text()).toContain('25kg')
    expect(wrapper.text()).toContain('2.5 / side')
    expect(wrapper.text()).not.toContain('empty bar')
  })

  it('carries on without plates when they cannot be loaded', async () => {
    apiMock.mockImplementation(async (url: string, options?: { method?: string }) => {
      if (options?.method === 'POST') return {}
      throw new Error('network')
    })
    const wrapper = await mountPanel(squat)
    await flushPromises()

    expect(wrapper.text()).toContain('20kg')
    expect(wrapper.text()).not.toContain('side')
    expect(wrapper.text()).not.toContain("Couldn't")

    await click(wrapper, 'This is it')
    await flushPromises()

    expect(apiMock).toHaveBeenCalledWith('/FamilyMembers/7/WorkWeights/Squat/CompleteRamp', {
      method: 'POST',
      body: { finalSetNumber: 1 }
    })
    expect(wrapper.emitted('complete')).toHaveLength(1)
  })

  it('ignores a slow answer for an earlier set once the lifter has moved on', async () => {
    let resolveFirst: (value: unknown) => void = () => {}
    apiMock.mockImplementation((url: string) =>
      url.endsWith('/1')
        ? new Promise((resolve) => (resolveFirst = resolve))
        : Promise.resolve(rampSet(2, 25, [2.5]))
    )
    const wrapper = await mountPanel(squat)

    await click(wrapper, 'next set')
    await flushPromises()
    resolveFirst(rampSet(1, 20, [])) // arrives late
    await flushPromises()

    expect(wrapper.text()).toContain('2.5 / side')
    expect(wrapper.text()).not.toContain('empty bar')
  })

  it('does not ask for plates on a lift that has none', async () => {
    const wrapper = await mountPanel(lift('LatPulldown', 20, 5, false))
    await flushPromises()

    expect(apiMock).not.toHaveBeenCalled()
    expect(wrapper.text()).toContain('20kg')
    expect(wrapper.text()).not.toContain('side')
  })
})
