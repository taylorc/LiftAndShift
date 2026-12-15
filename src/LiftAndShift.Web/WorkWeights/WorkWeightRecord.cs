namespace LiftAndShift.Web.WorkWeights;

// PlatesPerSide: plates in kg to load on each side of the bar, heaviest first. Empty for the bare bar and
// for lifts without plates.
public record WorkWeightRecord(int Id, int FamilyMemberId, string Lift, decimal WeightKg, int ConsecutiveFailures, List<decimal> PlatesPerSide);
