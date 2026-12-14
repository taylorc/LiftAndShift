using Ardalis.Specification;

namespace LiftAndShift.UnitTests.UseCases.WorkWeights;

public class GetWarmUpSetsHandlerHandleTests
{
  private readonly FamilyMemberId _testFamilyMemberId = FamilyMemberId.From(1);
  private readonly IReadRepository<LiftAndShift.Core.WorkWeightAggregate.WorkWeight> _repository = Substitute.For<IReadRepository<LiftAndShift.Core.WorkWeightAggregate.WorkWeight>>();
  private readonly GetWarmUpSetsHandler _handler;

  public GetWarmUpSetsHandlerHandleTests()
  {
    _handler = new GetWarmUpSetsHandler(_repository);
  }

  [Fact]
  public async Task ReturnsNotFoundGivenMissingWorkWeight()
  {
    var result = await _handler.Handle(new GetWarmUpSetsQuery(_testFamilyMemberId, Lift.Squat), CancellationToken.None);

    result.Status.ShouldBe(Ardalis.Result.ResultStatus.NotFound);
  }

  [Fact]
  public async Task ReturnsWarmUpSetsGivenExistingWorkWeight()
  {
    var workWeight = LiftAndShift.Core.WorkWeightAggregate.WorkWeight.CompleteRamp(_testFamilyMemberId, Lift.Squat, 3); // 30kg
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<LiftAndShift.Core.WorkWeightAggregate.WorkWeight>>(), Arg.Any<CancellationToken>())
      .Returns(Task.FromResult<LiftAndShift.Core.WorkWeightAggregate.WorkWeight?>(workWeight));

    var result = await _handler.Handle(new GetWarmUpSetsQuery(_testFamilyMemberId, Lift.Squat), CancellationToken.None);

    result.IsSuccess.ShouldBeTrue();
    result.Value.Select(s => s.WeightKg.Value).ShouldBe([20m, 25m]);
    result.Value[0].WeightKg.ShouldBe(WeightKg.From(20));
  }

  [Fact]
  public async Task PassesExtraStepsToTheCalculator()
  {
    var workWeight = LiftAndShift.Core.WorkWeightAggregate.WorkWeight.CompleteRamp(_testFamilyMemberId, Lift.Squat, 20); // 115kg
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<LiftAndShift.Core.WorkWeightAggregate.WorkWeight>>(), Arg.Any<CancellationToken>())
      .Returns(Task.FromResult<LiftAndShift.Core.WorkWeightAggregate.WorkWeight?>(workWeight));

    var defaultResult = await _handler.Handle(new GetWarmUpSetsQuery(_testFamilyMemberId, Lift.Squat), CancellationToken.None);
    var extraResult = await _handler.Handle(new GetWarmUpSetsQuery(_testFamilyMemberId, Lift.Squat, ExtraSteps: 1), CancellationToken.None);

    extraResult.Value.Count.ShouldBe(defaultResult.Value.Count + 1);
  }
}
