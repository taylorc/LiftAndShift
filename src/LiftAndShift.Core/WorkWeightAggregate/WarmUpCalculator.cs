using LiftAndShift.Core.Lifts;

namespace LiftAndShift.Core.WorkWeightAggregate;

/// <summary>
/// Builds the Warm-up ladder for a lift: a start set, then evenly spaced intermediate sets up to about
/// 90% of the Work Weight, with falling reps. Pure and deterministic.
/// </summary>
public static class WarmUpCalculator
{
  private const decimal TopTargetFraction = 0.9m;
  private const int DefaultMaxIntermediateSets = 4;
  private const int AbsoluteMaxIntermediateSets = 6;
  public const int MaxExtraSteps = 2;

  private static readonly int[][] RepTable =
  [
    [],
    [5],
    [5, 3],
    [5, 3, 2],
    [5, 3, 2, 1],
    [5, 3, 2, 1, 1],
    [5, 3, 2, 1, 1, 1]
  ];

  /// <summary>The reps for each intermediate set, by how many intermediate sets survive.</summary>
  public static IReadOnlyList<int> RepsFor(int intermediateSetCount) => RepTable[intermediateSetCount];

  public static IReadOnlyList<WarmUpSet> BuildLadder(Lift lift, WeightKg workWeight, int extraSteps = 0)
  {
    Guard.Against.OutOfRange(extraSteps, nameof(extraSteps), 0, MaxExtraSteps);

    var w = workWeight.Value;
    if (w <= Equipment.BarKg) return [];

    // A Work Weight at or below the lift's opening weight can't be warmed up to from it, so the
    // ladder starts at the bar instead (only Deadlift, whose opening weight is above the bar).
    var (start, startSets) = lift == Lift.Deadlift && w <= lift.OpeningWeightKg
      ? (Equipment.BarKg, 1)
      : (lift.OpeningWeightKg, lift.WarmUpStartSets);

    var top = TopTargetFraction * w;
    var n = Math.Clamp((int)Math.Ceiling((top - start) / lift.WarmUpJumpKg), 1, DefaultMaxIntermediateSets);
    n = Math.Min(n + extraSteps, AbsoluteMaxIntermediateSets);

    // Drop sets that round onto (or below) the previous load, or up to the Work Weight, *before*
    // assigning reps, so the surviving ladder always reads 5, 3, 2... with no gaps.
    var loads = new List<decimal>();
    var previous = start;
    for (var k = 1; k <= n; k++)
    {
      var load = RoundToNearest(start + (top - start) * k / n, Equipment.WarmUpRoundingKg);
      if (load <= previous || load >= w) continue;

      loads.Add(load);
      previous = load;
    }

    var reps = RepsFor(loads.Count);
    var ladder = new List<WarmUpSet> { SetOf(lift, start, 5, startSets) };
    for (var i = 0; i < loads.Count; i++)
    {
      ladder.Add(SetOf(lift, loads[i], reps[i], 1));
    }

    return ladder;
  }

  private static WarmUpSet SetOf(Lift lift, decimal loadKg, int reps, int sets) =>
    new(WeightKg.From(loadKg), reps, sets, lift.UsesPlates ? Equipment.PlatesPerSide(loadKg) : []);

  private static decimal RoundToNearest(decimal value, decimal step) =>
    Math.Round(value / step, MidpointRounding.AwayFromZero) * step;
}
