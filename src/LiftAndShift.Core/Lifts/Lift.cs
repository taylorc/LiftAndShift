namespace LiftAndShift.Core.Lifts;

public class Lift : SmartEnum<Lift>
{
  public static readonly Lift Squat = new(nameof(Squat), 1, openingWeightKg: 20m, incrementKg: 5m, workSetCount: 3, progressionIncrementKg: 5m, warmUpJumpKg: 25m, warmUpStartSets: 2, usesPlates: true);
  public static readonly Lift Press = new(nameof(Press), 2, openingWeightKg: 20m, incrementKg: 5m, workSetCount: 3, progressionIncrementKg: 2.5m, warmUpJumpKg: 10m, warmUpStartSets: 2, usesPlates: true);
  public static readonly Lift BenchPress = new(nameof(BenchPress), 3, openingWeightKg: 20m, incrementKg: 5m, workSetCount: 3, progressionIncrementKg: 2.5m, warmUpJumpKg: 15m, warmUpStartSets: 2, usesPlates: true);
  public static readonly Lift Deadlift = new(nameof(Deadlift), 4, openingWeightKg: 70m, incrementKg: 10m, workSetCount: 1, progressionIncrementKg: 5m, warmUpJumpKg: 30m, warmUpStartSets: 1, usesPlates: true);
  public static readonly Lift Row = new(nameof(Row), 5, openingWeightKg: 20m, incrementKg: 5m, workSetCount: 3, progressionIncrementKg: 2.5m, warmUpJumpKg: 15m, warmUpStartSets: 2, usesPlates: true);
  public static readonly Lift LatPulldown = new(nameof(LatPulldown), 6, openingWeightKg: 20m, incrementKg: 5m, workSetCount: 3, progressionIncrementKg: 2.5m, warmUpJumpKg: 15m, warmUpStartSets: 2, usesPlates: false);

  public decimal OpeningWeightKg { get; }
  public decimal IncrementKg { get; }
  public int WorkSetCount { get; }

  /// <summary>
  /// The amount Work Weight moves after a successful session for this lift. Distinct from
  /// <see cref="IncrementKg"/>, which is only used to climb the Ramp ladder to the opening Work Weight.
  /// </summary>
  public decimal ProgressionIncrementKg { get; }

  /// <summary>The largest preferred gap between sets in this lift's Warm-up ladder.</summary>
  public decimal WarmUpJumpKg { get; }

  /// <summary>How many sets of 5 the Warm-up ladder's first (start) set is done for.</summary>
  public int WarmUpStartSets { get; }

  /// <summary>Whether the lift is loaded with a bar and plates (false for the Lat Pulldown stack).</summary>
  public bool UsesPlates { get; }

  protected Lift(string name, int value, decimal openingWeightKg, decimal incrementKg, int workSetCount, decimal progressionIncrementKg, decimal warmUpJumpKg, int warmUpStartSets, bool usesPlates) : base(name, value)
  {
    OpeningWeightKg = openingWeightKg;
    IncrementKg = incrementKg;
    WorkSetCount = workSetCount;
    ProgressionIncrementKg = progressionIncrementKg;
    WarmUpJumpKg = warmUpJumpKg;
    WarmUpStartSets = warmUpStartSets;
    UsesPlates = usesPlates;
  }

  public decimal RampWeightForSet(int setNumber)
  {
    Guard.Against.NegativeOrZero(setNumber, nameof(setNumber));
    return OpeningWeightKg + (setNumber - 1) * IncrementKg;
  }
}
