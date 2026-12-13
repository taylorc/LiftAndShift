import { describe, expect, it } from 'vitest'
import { groupLoggedSets } from './groupLoggedSets'

describe('groupLoggedSets', () => {
  it('groups sets by lift with reps in set order', () => {
    const sets = [
      { id: 3, lift: 'Squat', weightKg: 90, setNumber: 3, repsAchieved: 4 },
      { id: 1, lift: 'Squat', weightKg: 90, setNumber: 1, repsAchieved: 5 },
      { id: 4, lift: 'Deadlift', weightKg: 125, setNumber: 1, repsAchieved: 5 },
      { id: 2, lift: 'Squat', weightKg: 90, setNumber: 2, repsAchieved: 5 }
    ]

    expect(groupLoggedSets(sets)).toEqual([
      { lift: 'Squat', weightKg: 90, repsPerSet: [5, 5, 4] },
      { lift: 'Deadlift', weightKg: 125, repsPerSet: [5] }
    ])
  })

  it('returns nothing for a session with no sets', () => {
    expect(groupLoggedSets([])).toEqual([])
  })
})
