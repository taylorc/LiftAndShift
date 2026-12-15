import { describe, expect, it } from 'vitest'
import { platesLabel } from './platesLabel'

describe('platesLabel', () => {
  it('lists the plates for each side, heaviest first', () => {
    expect(platesLabel([25, 25, 2.5], true)).toBe('25 + 25 + 2.5 / side')
    expect(platesLabel([10], true)).toBe('10 / side')
  })

  it('says "empty bar" when no plates are needed', () => {
    expect(platesLabel([], true)).toBe('empty bar')
  })

  it('says nothing for a lift without plates', () => {
    expect(platesLabel([], false)).toBeNull()
    expect(platesLabel([25], false)).toBeNull()
  })
})
