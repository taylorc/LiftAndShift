import type { WorkoutName } from '~/types'

// The programme alternates A/B, so the next workout is whichever one wasn't done last.
// With no history yet, start at A.
export function nextWorkout(lastWorkout: WorkoutName | null | undefined): WorkoutName {
  return lastWorkout === 'A' ? 'B' : 'A'
}
