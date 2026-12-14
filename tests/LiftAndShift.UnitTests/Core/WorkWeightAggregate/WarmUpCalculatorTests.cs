namespace LiftAndShift.UnitTests.Core.WorkWeightAggregate;

public class WarmUpCalculatorTests
{
  private static string Describe(IReadOnlyList<WarmUpSet> sets) =>
    string.Join(", ", sets.Select(s => $"{s.WeightKg.Value}x{s.Reps}x{s.Sets}"));

  private static IReadOnlyList<WarmUpSet> Build(string liftName, decimal workWeightKg, int extraSteps = 0) =>
    WarmUpCalculator.BuildLadder(Lift.FromName(liftName), WeightKg.From(workWeightKg), extraSteps);

  [Theory]
  [InlineData("Squat", 140, "20x5x2, 45x5x1, 75x3x1, 100x2x1, 125x1x1")] // G1: n capped at 4
  [InlineData("Squat", 60, "20x5x2, 35x5x1, 55x3x1")] // G2: n = 2
  [InlineData("BenchPress", 80, "20x5x2, 35x5x1, 45x3x1, 60x2x1, 70x1x1")] // G3
  [InlineData("Press", 50, "20x5x2, 30x5x1, 35x3x1, 45x2x1")] // G4: n = 3
  [InlineData("Deadlift", 160, "70x5x1, 95x5x1, 120x3x1, 145x2x1")] // G5
  [InlineData("Deadlift", 50, "20x5x1, 45x5x1")] // G6: start at the bar
  [InlineData("Press", 22.5, "20x5x2")] // G8: rounded 20 dropped as <= previous
  [InlineData("Row", 80, "20x5x2, 35x5x1, 45x3x1, 60x2x1, 70x1x1")] // G11: Bench parameters
  [InlineData("LatPulldown", 60, "20x5x2, 30x5x1, 45x3x1, 55x2x1")] // G12
  [InlineData("Squat", 126, "20x5x2, 45x5x1, 65x3x1, 90x2x1, 115x1x1")] // G15: non-multiple of 2.5 accepted
  [InlineData("Squat", 30, "20x5x2, 25x5x1")] // the Ramp result
  [InlineData("Deadlift", 75, "70x5x1")] // top target below the start load: everything dropped
  [InlineData("Deadlift", 70, "20x5x1, 40x5x1, 65x3x1")] // R4 boundary: W <= 70 starts at the bar
  public void BuildsTheGoldenLadder(string liftName, decimal workWeightKg, string expected)
  {
    Describe(Build(liftName, workWeightKg)).ShouldBe(expected);
  }

  [Theory]
  [InlineData("Squat", 20)] // G9
  [InlineData("Squat", 10)]
  [InlineData("Press", 20)]
  public void ReturnsNoSetsGivenAWorkWeightAtOrBelowTheBar(string liftName, decimal workWeightKg)
  {
    Build(liftName, workWeightKg).ShouldBeEmpty();
  }

  [Theory]
  [InlineData(1, "20x5x2, 40x5x1, 60x3x1, 85x2x1, 105x1x1, 125x1x1")] // G13
  [InlineData(2, "20x5x2, 40x5x1, 55x3x1, 75x2x1, 90x1x1, 110x1x1, 125x1x1")] // G14
  public void ExtraStepsAddIntermediateSetsAndRespaceTheLadder(int extraSteps, string expected)
  {
    Describe(Build("Squat", 140, extraSteps)).ShouldBe(expected);
  }

  [Fact]
  public void ExtraStepsNeverPushTheLadderPastSixIntermediateSets()
  {
    var ladder = Build("Squat", 300, extraSteps: 2);

    (ladder.Count - 1).ShouldBeLessThanOrEqualTo(6);
  }

  [Theory]
  [InlineData(-1)]
  [InlineData(3)]
  public void ThrowsGivenExtraStepsOutOfRange(int extraSteps)
  {
    Should.Throw<ArgumentOutOfRangeException>(() => Build("Squat", 140, extraSteps));
  }

  [Theory]
  [InlineData(20, new double[0])]
  [InlineData(70, new[] { 25.0 })]
  [InlineData(45, new[] { 10.0, 2.5 })]
  [InlineData(75, new[] { 25.0, 2.5 })]
  [InlineData(100, new[] { 25.0, 15.0 })]
  [InlineData(125, new[] { 25.0, 25.0, 2.5 })]
  [InlineData(145, new[] { 25.0, 25.0, 10.0, 2.5 })]
  public void PlatesPerSideAreChosenGreedilyFromHeaviest(double loadKg, double[] expected)
  {
    Equipment.PlatesPerSide((decimal)loadKg).ShouldBe(expected.Select(p => (decimal)p).ToList());
  }

  [Fact]
  public void TheLadderCarriesPlatesPerSideForPlateLifts()
  {
    var ladder = Build("Squat", 140);

    ladder[0].PlatesPerSide.ShouldBeEmpty(); // empty bar
    ladder[1].PlatesPerSide.ShouldBe([10m, 2.5m]); // 45
    ladder[4].PlatesPerSide.ShouldBe([25m, 25m, 2.5m]); // 125
  }

  [Fact]
  public void TheDeadliftLadderStartsWithOnePlatePerSide()
  {
    Build("Deadlift", 160)[0].PlatesPerSide.ShouldBe([25m]);
  }

  [Fact]
  public void LatPulldownSetsCarryNoPlates()
  {
    Build("LatPulldown", 60).ShouldAllBe(s => s.PlatesPerSide.Count == 0);
  }

  [Fact]
  public void SweepOfWorkWeightsHoldsEveryLadderInvariant()
  {
    foreach (var lift in Lift.List)
    {
      for (decimal workWeight = 0.5m; workWeight <= 400m; workWeight += 0.5m)
      {
        for (int extraSteps = 0; extraSteps <= 2; extraSteps++)
        {
          var ladder = WarmUpCalculator.BuildLadder(lift, WeightKg.From(workWeight), extraSteps);
          var context = $"{lift.Name} {workWeight}kg +{extraSteps}";

          // deterministic
          Describe(WarmUpCalculator.BuildLadder(lift, WeightKg.From(workWeight), extraSteps)).ShouldBe(Describe(ladder), context);

          if (ladder.Count == 0)
          {
            workWeight.ShouldBeLessThanOrEqualTo(Equipment.BarKg, context);
            continue;
          }

          var intermediates = ladder.Skip(1).ToList();
          var loads = ladder.Select(s => s.WeightKg.Value).ToList();

          // strictly increasing, all below the Work Weight
          for (int i = 1; i < loads.Count; i++) loads[i].ShouldBeGreaterThan(loads[i - 1], context);
          loads.ShouldAllBe(l => l < workWeight, context);

          // intermediates are multiples of 5kg, at most min(4 + extra, 6)
          intermediates.ShouldAllBe(s => s.WeightKg.Value % Equipment.WarmUpRoundingKg == 0, context);
          intermediates.Count.ShouldBeLessThanOrEqualTo(Math.Min(4 + extraSteps, 6), context);

          // reps follow the table for the surviving count, ending on the lightest reps
          intermediates.Select(s => s.Reps).ShouldBe(WarmUpCalculator.RepsFor(intermediates.Count), context);

          // every set of a plate lift is loadable; plates sum back to the load
          foreach (var set in ladder)
          {
            if (!lift.UsesPlates) { set.PlatesPerSide.ShouldBeEmpty(context); continue; }
            (Equipment.BarKg + 2 * set.PlatesPerSide.Sum()).ShouldBe(set.WeightKg.Value, context);
          }
        }
      }
    }
  }
}
