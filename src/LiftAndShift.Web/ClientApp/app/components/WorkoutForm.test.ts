// @vitest-environment nuxt
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { flushPromises } from '@vue/test-utils'
import { mockNuxtImport, mountSuspended } from '@nuxt/test-utils/runtime'
import type { Lift } from '~/types'
import WorkoutForm from './WorkoutForm.vue'

const apiMock = vi.hoisted(() => vi.fn())
mockNuxtImport('useApi', () => () => apiMock)
mockNuxtImport('useIdentityStore', () => () => ({ familyMemberId: 7 }))

const lift = (id: number, name: string, workSetCount = 3): Lift => ({
  id,
  name,
  openingWeightKg: 20,
  incrementKg: 5,
  workSetCount,
  usesPlates: true
})

const props = {
  liftsInWorkout: [lift(1, 'Squat'), lift(4, 'Deadlift', 1)],
  workWeights: { Squat: 40, Deadlift: 90 },
  platesByLift: { Squat: [10], Deadlift: [25, 10] },
  submitting: false,
  submitError: null
}

async function mountForm() {
  const wrapper = await mountSuspended(WorkoutForm, { props })
  await flushPromises()
  return wrapper
}

const cancelButton = (wrapper: Awaited<ReturnType<typeof mountForm>>) =>
  wrapper.findAll('button').find((b) => b.text() === 'Cancel workout')!

describe('WorkoutForm', () => {
  beforeEach(() => {
    apiMock.mockReset()
    apiMock.mockResolvedValue([
      { weightKg: 20, reps: 5, sets: 2, platesPerSide: [] },
      { weightKg: 35, reps: 3, sets: 1, platesPerSide: [5, 2.5] }
    ])
  })

  it('shows each lift its own warm-up, without repeating the work weight', async () => {
    const wrapper = await mountForm()

    expect(apiMock).toHaveBeenCalledWith('/FamilyMembers/7/WorkWeights/Squat/WarmUp', { query: { extraSteps: 0 } })
    expect(apiMock).toHaveBeenCalledWith('/FamilyMembers/7/WorkWeights/Deadlift/WarmUp', { query: { extraSteps: 0 } })
    expect(wrapper.text().match(/WARM-UP/g)).toHaveLength(2)
    expect(wrapper.text()).not.toContain('Work sets')
    expect(wrapper.text()).toContain('5 + 2.5 / side')
  })

  it("shows the plates to load per side under each lift's work weight", async () => {
    const wrapper = await mountForm()

    const text = wrapper.text()
    expect(text).toContain('10 / side')
    expect(text).toContain('25 + 10 / side')
  })

  it('says "empty bar" when the work weight is just the bar', async () => {
    apiMock.mockResolvedValue([]) // no warm-up, so the only plates text is the work weight's own
    const wrapper = await mountSuspended(WorkoutForm, {
      props: { ...props, liftsInWorkout: [lift(1, 'Squat')], workWeights: { Squat: 20 }, platesByLift: { Squat: [] } }
    })
    await flushPromises()

    expect(wrapper.text().match(/empty bar/g)).toHaveLength(1)
  })

  it('shows no plates for a stack machine', async () => {
    apiMock.mockResolvedValue([])
    const wrapper = await mountSuspended(WorkoutForm, {
      props: {
        ...props,
        liftsInWorkout: [{ ...lift(6, 'LatPulldown'), usesPlates: false }],
        workWeights: { LatPulldown: 40 },
        platesByLift: { LatPulldown: [] }
      }
    })
    await flushPromises()

    expect(wrapper.text()).not.toContain('empty bar')
    expect(wrapper.text()).not.toContain('side')
  })

  it('keeps the warm-up out of the rep inputs and the progress', async () => {
    const wrapper = await mountForm()

    expect(wrapper.findAll('input[type=number]')).toHaveLength(4)
    expect(wrapper.get('[data-testid=workout-progress]').attributes('data-level')).toBe('red')
  })

  it('starts every set at zero reps with a red indicator', async () => {
    const wrapper = await mountForm()

    const reps = wrapper.findAll('input[type=number]').map((i) => (i.element as HTMLInputElement).value)
    expect(reps).toEqual(['0', '0', '0', '0'])
    expect(wrapper.get('[data-testid=workout-progress]').attributes('data-level')).toBe('red')
  })

  it('turns orange part-way and green once every set has 5 reps', async () => {
    const wrapper = await mountForm()
    const inputs = wrapper.findAll('input[type=number]')
    const progress = () => wrapper.get('[data-testid=workout-progress]').attributes('data-level')

    await inputs[0]!.setValue(5)
    await inputs[1]!.setValue(5)
    expect(progress()).toBe('orange')

    await inputs[2]!.setValue(5)
    await inputs[3]!.setValue(4)
    expect(progress()).toBe('orange')

    await inputs[3]!.setValue(5)
    expect(progress()).toBe('green')
  })

  it('submits trimmed notes', async () => {
    const wrapper = await mountForm()

    await wrapper.get('textarea').setValue('  Felt strong  ')
    await wrapper.get('form').trigger('submit')

    const [payload] = wrapper.emitted('submit')![0] as [{ notes?: string }]
    expect(payload.notes).toBe('Felt strong')
  })

  it('cancels straight away when nothing has been entered', async () => {
    const wrapper = await mountForm()

    await cancelButton(wrapper).trigger('click')

    expect(wrapper.emitted('cancel')).toHaveLength(1)
  })

  it('asks before discarding entered reps, then cancels on confirm', async () => {
    const wrapper = await mountForm()
    await wrapper.findAll('input[type=number]')[0]!.setValue(5)

    await cancelButton(wrapper).trigger('click')
    expect(wrapper.emitted('cancel')).toBeUndefined()
    expect(wrapper.text()).toContain('Discard this workout?')

    const confirm = wrapper.findAll('button').find((b) => b.text() === 'Yes, discard')!
    await confirm.trigger('click')
    expect(wrapper.emitted('cancel')).toHaveLength(1)
  })
})
