namespace LiftAndShift.Web.Lifts;

public record LiftRecord(int Id, string Name, decimal OpeningWeightKg, decimal IncrementKg, int WorkSetCount, bool UsesPlates);
