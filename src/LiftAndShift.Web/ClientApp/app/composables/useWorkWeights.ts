import type { LiftName, WorkWeight, WorkWeightsByLift, WorkWeightsDetailsByLift } from '~/types'

// Fetches the current Work Weight for each named lift, for the active Family Member. A lift that
// hasn't been Ramped yet has no Work Weight - the API 404s for it, which we treat as `null` rather
// than an error, since "not yet ramped" is an expected, common state.
export function useWorkWeights() {
  const api = useApi()
  const identity = useIdentityStore()

  // The whole Work Weight, including the plates to load per side.
  async function fetchWorkWeightDetails(liftNames: LiftName[]): Promise<WorkWeightsDetailsByLift> {
    const entries = await Promise.all(
      liftNames.map(async (name) => {
        try {
          const workWeight = await api<WorkWeight>(
            `/FamilyMembers/${identity.familyMemberId}/WorkWeights/${name}`
          )
          return [name, workWeight] as const
        } catch {
          return [name, null] as const
        }
      })
    )
    return Object.fromEntries(entries)
  }

  // Just the weights in kg, for screens that don't show plates.
  async function fetchWorkWeights(liftNames: LiftName[]): Promise<WorkWeightsByLift> {
    const details = await fetchWorkWeightDetails(liftNames)
    return Object.fromEntries(
      Object.entries(details).map(([name, workWeight]) => [name, workWeight?.weightKg ?? null])
    )
  }

  return { fetchWorkWeights, fetchWorkWeightDetails }
}
