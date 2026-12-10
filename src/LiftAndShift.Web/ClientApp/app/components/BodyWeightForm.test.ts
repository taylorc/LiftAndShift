// @vitest-environment nuxt
import { describe, expect, it } from 'vitest'
import { mountSuspended } from '@nuxt/test-utils/runtime'
import BodyWeightForm from './BodyWeightForm.vue'

describe('BodyWeightForm', () => {
  it('logs a new entry and clears the weight afterwards', async () => {
    const wrapper = await mountSuspended(BodyWeightForm, {
      props: { submitting: false, error: null }
    })

    await wrapper.find('input[type="date"]').setValue('2026-10-12')
    await wrapper.find('input[type="number"]').setValue(82.5)
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')).toEqual([[{ recordedOn: '2026-10-12', bodyWeightKg: 82.5 }]])
    expect((wrapper.find('input[type="number"]').element as HTMLInputElement).value).toBe('')
    expect(wrapper.text()).not.toContain('Cancel')
  })

  it('prefills an existing entry, emits the correction and keeps the values', async () => {
    const wrapper = await mountSuspended(BodyWeightForm, {
      props: {
        submitting: false,
        error: null,
        initial: { recordedOn: '2026-10-12', bodyWeightKg: 852 },
        submitLabel: 'Save'
      }
    })

    expect((wrapper.find('input[type="date"]').element as HTMLInputElement).value).toBe(
      '2026-10-12'
    )
    expect((wrapper.find('input[type="number"]').element as HTMLInputElement).value).toBe('852')

    await wrapper.find('input[type="number"]').setValue(85.2)
    await wrapper.find('form').trigger('submit')

    expect(wrapper.emitted('submit')).toEqual([[{ recordedOn: '2026-10-12', bodyWeightKg: 85.2 }]])
    expect((wrapper.find('input[type="number"]').element as HTMLInputElement).value).toBe('85.2')
    expect(wrapper.find('button[type="submit"]').text()).toBe('Save')
  })

  it('emits cancel when editing is abandoned', async () => {
    const wrapper = await mountSuspended(BodyWeightForm, {
      props: {
        submitting: false,
        error: null,
        initial: { recordedOn: '2026-10-12', bodyWeightKg: 852 }
      }
    })

    await wrapper.find('button[type="button"]').trigger('click')

    expect(wrapper.emitted('cancel')).toHaveLength(1)
    expect(wrapper.emitted('submit')).toBeUndefined()
  })
})
