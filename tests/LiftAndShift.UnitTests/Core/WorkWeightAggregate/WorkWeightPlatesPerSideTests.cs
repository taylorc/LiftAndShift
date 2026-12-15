namespace LiftAndShift.UnitTests.Core.WorkWeightAggregate;

public class WorkWeightPlatesPerSideTests
{
  private readonly FamilyMemberId _testFamilyMemberId = FamilyMemberId.From(1);

  private WorkWeight WorkWeightAt(Lift lift, decimal weightKg) =>
    new(_testFamilyMemberId, lift, WeightKg.From(weightKg));

  [Theory]
  [InlineData("Squat", 20, new double[0])] // the bare bar
  [InlineData("Squat", 30, new[] { 5.0 })]
  [InlineData("Squat", 140, new[] { 25.0, 25.0, 10.0 })]
  [InlineData("Press", 22.5, new[] { 1.25 })]
  [InlineData("Deadlift", 70, new[] { 25.0 })]
  [InlineData("Deadlift", 142.5, new[] { 25.0, 25.0, 10.0, 1.25 })]
  public void ListsThePlatesToLoadOnEachSide(string liftName, decimal weightKg, double[] expected)
  {
    WorkWeightAt(Lift.FromName(liftName), weightKg).PlatesPerSide.ShouldBe(expected.Select(p => (decimal)p).ToList());
  }

  [Fact]
  public void HasNoPlatesForAStackMachine()
  {
    WorkWeightAt(Lift.LatPulldown, 60).PlatesPerSide.ShouldBeEmpty();
  }

  [Fact]
  public void PlatesAlwaysAddBackUpToTheWorkWeight()
  {
    foreach (var lift in Lift.List.Where(l => l.UsesPlates))
    {
      for (decimal kg = lift.OpeningWeightKg; kg <= 400m; kg += Equipment.SmallestLoadStepKg)
      {
        var plates = WorkWeightAt(lift, kg).PlatesPerSide;

        (Equipment.BarKg + 2 * plates.Sum()).ShouldBe(kg, $"{lift.Name} {kg}");
      }
    }
  }
}
