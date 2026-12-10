using LiftAndShift.Core.BodyMetricAggregate;
using LiftAndShift.Core.FamilyMemberAggregate;
using LiftAndShift.Core.WorkWeightAggregate;

namespace LiftAndShift.UseCases.BodyMetrics.Update;

public record UpdateBodyMetricCommand(
  FamilyMemberId FamilyMemberId,
  BodyMetricId BodyMetricId,
  DateOnly RecordedOn,
  WeightKg BodyWeightKg) : ICommand<Result<BodyMetricDto>>;
