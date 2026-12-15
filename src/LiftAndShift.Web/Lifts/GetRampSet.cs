using FluentValidation;
using LiftAndShift.Core.Lifts;
using LiftAndShift.UseCases.Lifts.GetRampSet;
using LiftAndShift.Web.Extensions;

namespace LiftAndShift.Web.Lifts;

public class GetRampSet(IMediator mediator) : Endpoint<GetRampSetRequest, RampSetRecord>
{
  public override void Configure()
  {
    Get(GetRampSetRequest.Route);
    AllowAnonymous();

    Summary(s =>
    {
      s.Summary = "Get one set of a lift's Ramp";
      s.Description = "The load for the given Ramp set (opening weight plus the lift's increment for each set after the first) and the plates to put on each side of the bar. Nothing is persisted and no Family Member is involved: the Ramp is the same for everyone.";
      s.ExampleRequest = new GetRampSetRequest { Lift = "Deadlift", SetNumber = 3 };
      s.ResponseExamples[200] = new RampSetRecord(3, 90, [25, 10]);

      s.Responses[200] = "Ramp set returned successfully";
      s.Responses[400] = $"Unknown lift, or a set number outside 1-{GetRampSetQuery.MaxSetNumber}";
    });

    Tags("Lifts");

    Description(builder => builder
      .Produces<RampSetRecord>(200, "application/json")
      .ProducesProblem(400));
  }

  public override async Task HandleAsync(GetRampSetRequest request, CancellationToken ct)
  {
    var lift = Lift.FromName(request.Lift!, ignoreCase: true);
    var rampSet = await mediator.Send(new GetRampSetQuery(lift, request.SetNumber), ct);

    await Send.OkAsync(new RampSetRecord(rampSet.SetNumber, rampSet.WeightKg, rampSet.PlatesPerSide.ToList()), ct);
  }
}

public class GetRampSetRequest
{
  public const string Route = "/Lifts/{Lift}/Ramp/{SetNumber:int}";
  public static string BuildRoute(string lift, int setNumber) => Route.BuildRoute(lift, setNumber);

  public string? Lift { get; set; }
  public int SetNumber { get; set; }
}

public class GetRampSetValidator : Validator<GetRampSetRequest>
{
  public GetRampSetValidator()
  {
    RuleFor(x => x.Lift)
      .NotEmpty()
      .MustBeAKnownLift();

    RuleFor(x => x.SetNumber)
      .InclusiveBetween(1, GetRampSetQuery.MaxSetNumber);
  }
}
