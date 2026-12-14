namespace LiftAndShift.UseCases.Lifts;
public record LiftDto(int Id, string Name, decimal OpeningWeightKg, decimal IncrementKg, int WorkSetCount, bool UsesPlates);
