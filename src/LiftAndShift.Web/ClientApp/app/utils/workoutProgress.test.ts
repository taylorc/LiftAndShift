import { describe, expect, it } from 'vitest'
import { progressLevel, workoutProgressPercent } from './workoutProgress'

describe('workoutProgressPercent', () => {
  it('is 0 when no reps are done', () => {
    expect(workoutProgressPercent({ Squat: [0, 0, 0], Deadlift: [0] })).toBe(0)
  })

  it('is 100 when every set hits 5 reps', () => {
    expect(workoutProgressPercent({ Squat: [5, 5, 5], Deadlift: [5] })).toBe(100)
  })

  it('counts partial sets proportionally', () => {
    expect(workoutProgressPercent({ Squat: [5, 5, 0], Deadlift: [0] })).toBe(50)
  })

  it('ignores reps beyond the target for a set', () => {
    expect(workoutProgressPercent({ Squat: [10, 0, 0] })).toBeCloseTo(33.33, 1)
  })

  it('treats blank or negative entries as zero', () => {
    expect(workoutProgressPercent({ Squat: [Number.NaN, -3, 5] })).toBeCloseTo(33.33, 1)
  })

  it('is 0 when there are no sets', () => {
    expect(workoutProgressPercent({})).toBe(0)
  })
})

describe('progressLevel', () => {
  it.each([
    [0, 'red'],
    [25, 'red'],
    [26, 'orange'],
    [90, 'orange'],
    [99, 'orange'],
    [100, 'green']
  ] as const)('%s%% is %s', (percent, level) => {
    expect(progressLevel(percent)).toBe(level)
  })
})
