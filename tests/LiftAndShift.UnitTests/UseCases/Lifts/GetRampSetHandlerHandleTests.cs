using LiftAndShift.UseCases.Lifts.GetRampSet;

namespace LiftAndShift.UnitTests.UseCases.Lifts;

public class GetRampSetHandlerHandleTests
{
  private readonly GetRampSetHandler _handler = new();

  [Theory]
  [InlineData("Squat", 1, 20, new double[0])] // the bare bar
  [InlineData("Squat", 3, 30, new[] { 5.0 })]
  [InlineData("Press", 2, 25, new[] { 2.5 })]
  [InlineData("Deadlift", 1, 70, new[] { 25.0 })]
  [InlineData("Deadlift", 3, 90, new[] { 25.0, 10.0 })]
  public async Task ReturnsTheWeightAndPlatesForARampSet(string liftName, int setNumber, decimal expectedKg, double[] expectedPlates)
  {
    var result = await _handler.Handle(new GetRampSetQuery(Lift.FromName(liftName), setNumber), CancellationToken.None);

    result.SetNumber.ShouldBe(setNumber);
    result.WeightKg.ShouldBe(expectedKg);
    result.PlatesPerSide.ShouldBe(expectedPlates.Select(p => (decimal)p).ToList());
  }

  [Fact]
  public async Task ReturnsNoPlatesForAStackMachine()
  {
    var result = await _handler.Handle(new GetRampSetQuery(Lift.LatPulldown, 4), CancellationToken.None);

    result.WeightKg.ShouldBe(35m);
    result.PlatesPerSide.ShouldBeEmpty();
  }

  [Fact]
  public async Task EveryRampSetIsLoadableForEveryPlateLift()
  {
    foreach (var lift in Lift.List.Where(l => l.UsesPlates))
    {
      for (int set = 1; set <= GetRampSetQuery.MaxSetNumber; set++)
      {
        var result = await _handler.Handle(new GetRampSetQuery(lift, set), CancellationToken.None);

        (Equipment.BarKg + 2 * result.PlatesPerSide.Sum()).ShouldBe(result.WeightKg, $"{lift.Name} set {set}");
      }
    }
  }
}
