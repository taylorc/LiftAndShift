namespace LiftAndShift.Core.WorkWeightAggregate;

/// <param name="Sets">How many times the set is repeated (2 for the start set of most lifts, otherwise 1).</param>
/// <param name="PlatesPerSide">Plates in kg to load on each side, heaviest first. Empty for the bare bar and for lifts that don't use plates.</param>
public record WarmUpSet(WeightKg WeightKg, int Reps, int Sets, IReadOnlyList<decimal> PlatesPerSide);
