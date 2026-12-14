// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mountSuspended } from '@nuxt/test-utils/runtime'
import type { Lift } from '~/types'
import WorkoutForm from './WorkoutForm.vue'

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
  submitting: false,
  submitError: null
}

async function mountForm() {
  return mountSuspended(WorkoutForm, { props })
}

describe('WorkoutForm', () => {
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

    await wrapper.get('button:not([type=submit])').trigger('click')

    expect(wrapper.emitted('cancel')).toHaveLength(1)
  })

  it('asks before discarding entered reps, then cancels on confirm', async () => {
    const wrapper = await mountForm()
    await wrapper.findAll('input[type=number]')[0]!.setValue(5)

    await wrapper.get('button:not([type=submit])').trigger('click')
    expect(wrapper.emitted('cancel')).toBeUndefined()
    expect(wrapper.text()).toContain('Discard this workout?')

    const confirm = wrapper.findAll('button').find((b) => b.text() === 'Yes, discard')!
    await confirm.trigger('click')
    expect(wrapper.emitted('cancel')).toHaveLength(1)
  })
})
