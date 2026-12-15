namespace LiftAndShift.UseCases.Lifts.GetRampSet;

public record RampSetDto(int SetNumber, decimal WeightKg, IReadOnlyList<decimal> PlatesPerSide);
