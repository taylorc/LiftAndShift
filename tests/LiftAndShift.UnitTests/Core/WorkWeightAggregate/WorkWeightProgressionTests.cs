namespace LiftAndShift.UnitTests.Core.WorkWeightAggregate;

public class WorkWeightProgressionTests
{
  private readonly FamilyMemberId _testFamilyMemberId = FamilyMemberId.From(1);

  [Fact]
  public void RecordSuccessIncreasesWeightByProgressionIncrementForA5kgLift()
  {
    var workWeight = WorkWeight.CompleteRamp(_testFamilyMemberId, Lift.Squat, finalSetNumber: 3); // 30kg

    workWeight.RecordSuccess();

    workWeight.WeightKg.ShouldBe(WeightKg.From(35));
    workWeight.ConsecutiveFailures.ShouldBe(0);
  }

  [Fact]
  public void RecordSuccessIncreasesWeightByProgressionIncrementForA2Point5kgLift()
  {
    var workWeight = WorkWeight.CompleteRamp(_testFamilyMemberId, Lift.Press, finalSetNumber: 3); // 30kg

    workWeight.RecordSuccess();

    workWeight.WeightKg.ShouldBe(WeightKg.From(32.5m));
  }

  [Fact]
  public void RecordSuccessResetsAnExistingFailureStreak()
  {
    var workWeight = WorkWeight.CompleteRamp(_testFamilyMemberId, Lift.Squat, finalSetNumber: 3);
    workWeight.RecordFailure();

    workWeight.RecordSuccess();

    workWeight.ConsecutiveFailures.ShouldBe(0);
  }

  [Fact]
  public void FirstFailureOnlyMarksTheStreakAndLeavesWeightUnchanged()
  {
    var workWeight = WorkWeight.CompleteRamp(_testFamilyMemberId, Lift.Squat, finalSetNumber: 3); // 30kg

    bool deloaded = workWeight.RecordFailure();

    deloaded.ShouldBeFalse();
    workWeight.WeightKg.ShouldBe(WeightKg.From(30));
    workWeight.ConsecutiveFailures.ShouldBe(1);
  }

  [Fact]
  public void SecondConsecutiveFailureDeloadsByTenPercentRoundedDownTo2Point5kgAndResetsStreak()
  {
    var workWeight = WorkWeight.CompleteRamp(_testFamilyMemberId, Lift.Squat, finalSetNumber: 3); // 30kg
    workWeight.RecordFailure();

    bool deloaded = workWeight.RecordFailure();

    deloaded.ShouldBeTrue();
    workWeight.WeightKg.ShouldBe(WeightKg.From(25)); // 30 * 0.9 = 27, rounded down to a multiple of 2.5
    workWeight.ConsecutiveFailures.ShouldBe(0);
  }

  [Fact]
  public void ASuccessBetweenTwoFailuresPreventsADeload()
  {
    var workWeight = WorkWeight.CompleteRamp(_testFamilyMemberId, Lift.Squat, finalSetNumber: 3); // 30kg
    workWeight.RecordFailure(); // streak = 1
    workWeight.RecordSuccess(); // streak reset, weight = 35

    bool deloaded = workWeight.RecordFailure(); // only the "first" failure again

    deloaded.ShouldBeFalse();
    workWeight.WeightKg.ShouldBe(WeightKg.From(35));
    workWeight.ConsecutiveFailures.ShouldBe(1);
  }

  [Fact]
  public void ADeloadNeverDropsBelowTheLiftsOpeningWeight()
  {
    var workWeight = new WorkWeight(_testFamilyMemberId, Lift.Squat, WeightKg.From(Lift.Squat.OpeningWeightKg)); // 20kg
    workWeight.RecordFailure(); // streak = 1

    bool deloaded = workWeight.RecordFailure(); // would compute floor(20 * 0.9) = 18, but floors at 20

    deloaded.ShouldBeTrue();
    workWeight.WeightKg.ShouldBe(WeightKg.From(20));
    workWeight.ConsecutiveFailures.ShouldBe(0);
  }

  [Fact]
  public void ADeloadThatWouldCrossTheFloorLandsExactlyOnIt()
  {
    var workWeight = new WorkWeight(_testFamilyMemberId, Lift.Deadlift, WeightKg.From(72.5m)); // just above the 70kg floor
    workWeight.RecordFailure(); // streak = 1

    workWeight.RecordFailure(); // would compute 72.5 * 0.9 = 65.25 -> 65, but floors at 70

    workWeight.WeightKg.ShouldBe(WeightKg.From(70));
  }

  [Theory]
  [InlineData("Squat", 30, 25)] // 27
  [InlineData("Squat", 100, 90)] // 90
  [InlineData("Squat", 140, 125)] // 126
  [InlineData("Press", 57.5, 50)] // 51.75
  [InlineData("BenchPress", 35, 30)] // 31.5
  [InlineData("Deadlift", 160, 142.5)] // 144
  public void DeloadRoundsDownToTheNearest2Point5kg(string liftName, decimal startKg, decimal expectedKg)
  {
    var workWeight = new WorkWeight(_testFamilyMemberId, Lift.FromName(liftName), WeightKg.From(startKg));
    workWeight.RecordFailure();

    workWeight.RecordFailure();

    workWeight.WeightKg.ShouldBe(WeightKg.From(expectedKg));
  }

  [Theory]
  [InlineData(27)]
  [InlineData(21)]
  [InlineData(29.5)]
  [InlineData(32.4)]
  public void RejectsAWorkWeightThatIsNotAMultipleOf2Point5kg(decimal weightKg)
  {
    Should.Throw<ArgumentException>(() => new WorkWeight(_testFamilyMemberId, Lift.Squat, WeightKg.From(weightKg)));
  }

  [Theory]
  [InlineData(20)]
  [InlineData(22.5)]
  [InlineData(27.5)]
  [InlineData(100)]
  public void AcceptsAWorkWeightThatIsAMultipleOf2Point5kg(decimal weightKg)
  {
    new WorkWeight(_testFamilyMemberId, Lift.Squat, WeightKg.From(weightKg)).WeightKg.Value.ShouldBe(weightKg);
  }

  [Fact]
  public void EveryLiftsProgressionIncrementKeepsTheWorkWeightLoadable()
  {
    foreach (var lift in Lift.List)
    {
      (lift.ProgressionIncrementKg % Equipment.SmallestLoadStepKg).ShouldBe(0m, lift.Name);
      (lift.OpeningWeightKg % Equipment.SmallestLoadStepKg).ShouldBe(0m, lift.Name);
    }
  }

  [Fact]
  public void EveryRampWeightIsLoadable()
  {
    foreach (var lift in Lift.List)
    {
      for (int set = 1; set <= 100; set++)
      {
        (lift.RampWeightForSet(set) % Equipment.SmallestLoadStepKg).ShouldBe(0m, $"{lift.Name} set {set}");
      }
    }
  }

  [Fact]
  public void SweepOfDeloadsAlwaysLandsOnALoadableWeightWithinTheFloor()
  {
    foreach (var lift in Lift.List)
    {
      for (decimal kg = lift.OpeningWeightKg; kg <= 400m; kg += Equipment.SmallestLoadStepKg)
      {
        var workWeight = new WorkWeight(_testFamilyMemberId, lift, WeightKg.From(kg));
        workWeight.RecordFailure();
        workWeight.RecordFailure();

        var after = workWeight.WeightKg.Value;
        (after % Equipment.SmallestLoadStepKg).ShouldBe(0m, $"{lift.Name} {kg}");
        after.ShouldBeGreaterThanOrEqualTo(lift.OpeningWeightKg, $"{lift.Name} {kg}");
        after.ShouldBeLessThanOrEqualTo(kg, $"{lift.Name} {kg}");
        after.ShouldBeGreaterThanOrEqualTo(Math.Min(kg, kg * 0.9m - Equipment.SmallestLoadStepKg), $"{lift.Name} {kg}");
      }
    }
  }
}
