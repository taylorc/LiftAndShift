using LiftAndShift.Core.FamilyMemberAggregate;
using LiftAndShift.Core.Lifts;

namespace LiftAndShift.Core.WorkWeightAggregate;

public class WorkWeight(FamilyMemberId familyMemberId, Lift lift, WeightKg weightKg) : EntityBase<WorkWeight, WorkWeightId>, IAggregateRoot
{
  private const decimal DeloadMultiplier = 0.9m;

  public FamilyMemberId FamilyMemberId { get; private set; } = familyMemberId;
  public Lift Lift { get; private set; } = lift;
  public WeightKg WeightKg { get; private set; } = EnsureLoadable(weightKg);
  public int ConsecutiveFailures { get; private set; }

  /// <summary>
  /// The plates to load on each side of the bar for this Work Weight, heaviest first. Empty for the bare
  /// bar and for lifts that don't use plates (Lat Pulldown). Derived, not stored.
  /// </summary>
  public IReadOnlyList<decimal> PlatesPerSide => Lift.UsesPlates ? Equipment.PlatesPerSide(WeightKg.Value) : [];

  public static WorkWeight CompleteRamp(FamilyMemberId familyMemberId, Lift lift, int finalSetNumber) =>
    new(familyMemberId, lift, WeightKg.From(lift.RampWeightForSet(finalSetNumber)));

  /// <summary>
  /// Records a session where every set for this lift hit its rep target: Work Weight climbs by the
  /// lift's Progression Increment, and any failure streak is cleared.
  /// </summary>
  public void RecordSuccess()
  {
    WeightKg = WeightKg.From(WeightKg.Value + Lift.ProgressionIncrementKg);
    ConsecutiveFailures = 0;
  }

  /// <summary>
  /// Records a session where at least one set for this lift missed its rep target. The first failure
  /// only marks the streak; the second *consecutive* failure at the same Work Weight deloads it by 10%
  /// (rounded down to a multiple of 2.5kg so it stays loadable, never below the lift's opening weight) and resets the
  /// streak. Returns whether this call deloaded (the rule fired, even if the floor left the weight
  /// unchanged) - not whether the weight actually decreased.
  /// </summary>
  public bool RecordFailure()
  {
    if (ConsecutiveFailures >= 1)
    {
      WeightKg = PercentageOfWorkWeight(DeloadMultiplier);
      ConsecutiveFailures = 0;
      return true;
    }

    ConsecutiveFailures = 1;
    return false;
  }

  /// <summary>
  /// The Warm-up ladder leading up to (but not including) this Work Weight. See <see cref="WarmUpCalculator"/>.
  /// <paramref name="extraSteps"/> (0-2) adds intermediate sets beyond the default cap of four.
  /// </summary>
  public IReadOnlyList<WarmUpSet> CalculateWarmUpSets(int extraSteps = 0) =>
    WarmUpCalculator.BuildLadder(Lift, WeightKg, extraSteps);

  /// <summary>
  /// The given fraction of the current Work Weight, rounded down to a multiple of the smallest loadable
  /// step (so it can always be put on the bar) and never below the lift's opening weight.
  /// </summary>
  private WeightKg PercentageOfWorkWeight(decimal percentage)
  {
    var step = Equipment.SmallestLoadStepKg;
    var roundedDown = Math.Floor(WeightKg.Value * percentage / step) * step;

    return WeightKg.From(Math.Max(Lift.OpeningWeightKg, roundedDown));
  }

  // A Work Weight that isn't a multiple of the smallest loadable step can't be put on the bar, and every
  // later progression would carry the same error forward, so it is refused outright.
  private static WeightKg EnsureLoadable(WeightKg weightKg)
  {
    if (weightKg.Value % Equipment.SmallestLoadStepKg != 0)
    {
      throw new ArgumentException(
        $"A Work Weight must be a multiple of {Equipment.SmallestLoadStepKg}kg to be loadable, but was {weightKg.Value}kg.",
        nameof(weightKg));
    }

    return weightKg;
  }
}
