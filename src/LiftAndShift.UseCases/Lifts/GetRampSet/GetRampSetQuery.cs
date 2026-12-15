using LiftAndShift.Core.Lifts;

namespace LiftAndShift.UseCases.Lifts.GetRampSet;

public record GetRampSetQuery(Lift Lift, int SetNumber) : IQuery<RampSetDto>
{
  /// <summary>The Ramp has no natural end, so this is a sanity limit on the set number (100 sets is over 500kg).</summary>
  public const int MaxSetNumber = 100;
}
