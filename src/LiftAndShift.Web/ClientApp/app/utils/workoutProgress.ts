// Reps every set is expected to hit - mirrors WorkoutSession.RequiredRepsPerSet on the API.
export const TARGET_REPS_PER_SET = 5

export type ProgressLevel = 'red' | 'orange' | 'green'

// How much of the prescribed work has been done, 0-100. Reps beyond the per-set target don't count
// towards the total, so an extra rep on one set can't hide a missed rep on another.
export function workoutProgressPercent(repsByLift: Record<string, number[]>): number {
  const sets = Object.values(repsByLift).flat()
  if (sets.length === 0) return 0

  const done = sets.reduce(
    (total, reps) => total + Math.min(Math.max(Number(reps) || 0, 0), TARGET_REPS_PER_SET),
    0
  )
  return (done / (sets.length * TARGET_REPS_PER_SET)) * 100
}

// Green only when everything is done, red for 25% or less, orange for everything in between.
export function progressLevel(percent: number): ProgressLevel {
  if (percent >= 100) return 'green'
  if (percent <= 25) return 'red'
  return 'orange'
}
