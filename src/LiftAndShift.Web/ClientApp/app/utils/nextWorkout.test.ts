import { describe, expect, it } from 'vitest'
import { nextWorkout } from './nextWorkout'

describe('nextWorkout', () => {
  it('suggests B after A', () => {
    expect(nextWorkout('A')).toBe('B')
  })

  it('suggests A after B', () => {
    expect(nextWorkout('B')).toBe('A')
  })

  it('starts at A when nothing has been logged', () => {
    expect(nextWorkout(null)).toBe('A')
    expect(nextWorkout(undefined)).toBe('A')
  })
})
