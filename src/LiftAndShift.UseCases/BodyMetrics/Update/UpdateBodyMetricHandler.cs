using LiftAndShift.Core.BodyMetricAggregate;
using LiftAndShift.Core.BodyMetricAggregate.Specifications;

namespace LiftAndShift.UseCases.BodyMetrics.Update;

public class UpdateBodyMetricHandler(IRepository<BodyMetric> _repository)
  : ICommandHandler<UpdateBodyMetricCommand, Result<BodyMetricDto>>
{
  public async ValueTask<Result<BodyMetricDto>> Handle(UpdateBodyMetricCommand command, CancellationToken ct)
  {
    // Scoped to the Family Member, so one member can't edit another member's entry.
    var spec = new BodyMetricByFamilyMemberIdAndIdSpec(command.FamilyMemberId, command.BodyMetricId);
    var bodyMetric = await _repository.FirstOrDefaultAsync(spec, ct);
    if (bodyMetric == null) return Result.NotFound();

    bodyMetric.Correct(command.RecordedOn, command.BodyWeightKg);
    await _repository.UpdateAsync(bodyMetric, ct);

    return BodyMetricDto.FromEntity(bodyMetric);
  }
}
