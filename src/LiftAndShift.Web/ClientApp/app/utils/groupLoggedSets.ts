import type { LiftName, LoggedSet } from '~/types'

export interface LoggedLiftSummary {
  lift: LiftName
  weightKg: number
  repsPerSet: number[]
}

// Collapses a session's flat set list into one entry per lift (in first-seen order), with the reps
// for each set in set order. A session logs each lift at a single weight, so one weight per lift.
export function groupLoggedSets(sets: LoggedSet[]): LoggedLiftSummary[] {
  const byLift = new Map<LiftName, LoggedLiftSummary>()

  for (const set of [...sets].sort((a, b) => a.setNumber - b.setNumber)) {
    const existing = byLift.get(set.lift)
    if (existing) {
      existing.repsPerSet.push(set.repsAchieved)
    } else {
      byLift.set(set.lift, { lift: set.lift, weightKg: set.weightKg, repsPerSet: [set.repsAchieved] })
    }
  }

  return [...byLift.values()]
}
