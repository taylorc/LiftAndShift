namespace LiftAndShift.UnitTests.Core.BodyMetricAggregate;

public class BodyMetricCorrectTests
{
  [Fact]
  public void ReplacesRecordedOnAndBodyWeightButKeepsFamilyMember()
  {
    var familyMemberId = FamilyMemberId.From(1);
    var bodyMetric = new BodyMetric(familyMemberId, new DateOnly(2026, 10, 12), WeightKg.From(852m));

    bodyMetric.Correct(new DateOnly(2026, 10, 11), WeightKg.From(85.2m));

    bodyMetric.FamilyMemberId.ShouldBe(familyMemberId);
    bodyMetric.RecordedOn.ShouldBe(new DateOnly(2026, 10, 11));
    bodyMetric.BodyWeightKg.ShouldBe(WeightKg.From(85.2m));
  }
}
