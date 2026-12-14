namespace LiftAndShift.UnitTests.Core.WorkWeightAggregate;

public class WorkWeightCalculateWarmUpSetsTests
{
  private readonly FamilyMemberId _testFamilyMemberId = FamilyMemberId.From(1);

  private WorkWeight WorkWeightAt(Lift lift, decimal weightKg) =>
    new(_testFamilyMemberId, lift, WeightKg.From(weightKg));

  [Fact]
  public void BuildsTheLadderForItsLiftAndCurrentWeight()
  {
    var warmUpSets = WorkWeightAt(Lift.Squat, 140).CalculateWarmUpSets();

    warmUpSets.Select(s => (s.WeightKg.Value, s.Reps, s.Sets)).ShouldBe(
    [
      (20m, 5, 2),
      (45m, 5, 1),
      (75m, 3, 1),
      (100m, 2, 1),
      (125m, 1, 1)
    ]);
  }

  [Fact]
  public void PassesExtraStepsThrough()
  {
    var warmUpSets = WorkWeightAt(Lift.Squat, 140).CalculateWarmUpSets(extraSteps: 1);

    warmUpSets.Count.ShouldBe(6);
  }

  [Fact]
  public void FollowsTheWorkWeightAfterProgression()
  {
    var workWeight = WorkWeightAt(Lift.Squat, 140);
    workWeight.RecordSuccess(); // 145kg

    workWeight.CalculateWarmUpSets()[^1].WeightKg.ShouldBe(WeightKg.From(130)); // 0.9 * 145 = 130.5 -> 130
  }
}
