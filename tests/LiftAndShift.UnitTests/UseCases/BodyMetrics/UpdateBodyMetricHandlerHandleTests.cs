using Ardalis.Specification;

namespace LiftAndShift.UnitTests.UseCases.BodyMetrics;

public class UpdateBodyMetricHandlerHandleTests
{
  private readonly FamilyMemberId _testFamilyMemberId = FamilyMemberId.From(1);
  private readonly BodyMetricId _testBodyMetricId = BodyMetricId.From(1);
  private readonly IRepository<BodyMetric> _repository = Substitute.For<IRepository<BodyMetric>>();
  private readonly UpdateBodyMetricHandler _handler;

  public UpdateBodyMetricHandlerHandleTests()
  {
    _handler = new UpdateBodyMetricHandler(_repository);
  }

  [Fact]
  public async Task ReturnsNotFoundAndDoesNotUpdateGivenMissingEntry()
  {
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<BodyMetric>>(), Arg.Any<CancellationToken>())
      .Returns(Task.FromResult<BodyMetric?>(null));

    var result = await _handler.Handle(
      new UpdateBodyMetricCommand(_testFamilyMemberId, _testBodyMetricId, new DateOnly(2026, 10, 12), WeightKg.From(82.5m)),
      CancellationToken.None);

    result.Status.ShouldBe(Ardalis.Result.ResultStatus.NotFound);
    await _repository.DidNotReceive().UpdateAsync(Arg.Any<BodyMetric>(), Arg.Any<CancellationToken>());
  }

  [Fact]
  public async Task CorrectsPersistsAndReturnsEntryGivenExistingEntry()
  {
    var existing = new BodyMetric(_testFamilyMemberId, new DateOnly(2026, 10, 12), WeightKg.From(852m));
    _repository.FirstOrDefaultAsync(Arg.Any<ISpecification<BodyMetric>>(), Arg.Any<CancellationToken>())
      .Returns(Task.FromResult<BodyMetric?>(existing));

    var result = await _handler.Handle(
      new UpdateBodyMetricCommand(_testFamilyMemberId, _testBodyMetricId, new DateOnly(2026, 10, 11), WeightKg.From(85.2m)),
      CancellationToken.None);

    result.IsSuccess.ShouldBeTrue();
    result.Value.FamilyMemberId.ShouldBe(_testFamilyMemberId);
    result.Value.RecordedOn.ShouldBe(new DateOnly(2026, 10, 11));
    result.Value.BodyWeightKg.ShouldBe(WeightKg.From(85.2m));
    await _repository.Received(1).UpdateAsync(
      Arg.Is<BodyMetric>(m => m.BodyWeightKg == WeightKg.From(85.2m)),
      Arg.Any<CancellationToken>());
  }
}
