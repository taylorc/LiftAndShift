using LiftAndShift.Core.Lifts;

namespace LiftAndShift.UseCases.Lifts.GetRampSet;

public class GetRampSetHandler : IQueryHandler<GetRampSetQuery, RampSetDto>
{
  public ValueTask<RampSetDto> Handle(GetRampSetQuery request, CancellationToken cancellationToken)
  {
    var weightKg = request.Lift.RampWeightForSet(request.SetNumber);
    IReadOnlyList<decimal> plates = request.Lift.UsesPlates ? Equipment.PlatesPerSide(weightKg) : [];

    return ValueTask.FromResult(new RampSetDto(request.SetNumber, weightKg, plates));
  }
}
