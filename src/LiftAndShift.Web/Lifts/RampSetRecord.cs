namespace LiftAndShift.Web.Lifts;

// PlatesPerSide: plates in kg to load on each side of the bar, heaviest first. Empty for the bare bar and
// for lifts without plates.
public record RampSetRecord(int SetNumber, decimal WeightKg, List<decimal> PlatesPerSide);
