using LiftAndShift.Core.FamilyMemberAggregate;
using LiftAndShift.Core.Lifts;
using LiftAndShift.Core.WorkWeightAggregate;
using LiftAndShift.UseCases.WorkWeights.WarmUp;
using LiftAndShift.Web.Extensions;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LiftAndShift.Web.WorkWeights;

public class WarmUp(IMediator mediator)
  : Endpoint<GetWarmUpSetsRequest,
             Results<Ok<List<WarmUpSetRecord>>,
                     NotFound,
                     ProblemHttpResult>,
             GetWarmUpSetsMapper>
{
  public override void Configure()
  {
    Get(GetWarmUpSetsRequest.Route);
    AllowAnonymous();

    Summary(s =>
    {
      s.Summary = "Get the warm-up sets for a family member's lift";
      s.Description = "Computes the warm-up ladder leading up to (but not including) the family member's current Work Weight for the specified lift: a start set, then evenly spaced intermediate sets up to about 90% of the Work Weight, each with the plates to load per side. Nothing is persisted - this is recomputed from the current Work Weight on every call. Optional extraSteps (0-2) adds intermediate sets beyond the default cap of four.";
      s.ExampleRequest = new GetWarmUpSetsRequest { FamilyMemberId = 1, Lift = "Squat" };
      s.ResponseExamples[200] = new List<WarmUpSetRecord>
      {
        new(20, 5, 2, []),
        new(45, 5, 1, [10, 2.5m]),
        new(75, 3, 1, [25, 2.5m]),
        new(100, 2, 1, [25, 15]),
        new(125, 1, 1, [25, 25, 2.5m])
      };

      s.Responses[200] = "Warm-up sets computed successfully";
      s.Responses[400] = "Unknown lift, or extraSteps outside 0-2";
      s.Responses[404] = "Family member, lift, or Work Weight not found (lift not yet Ramped)";
    });

    Tags("WorkWeights");

    Description(builder => builder
      .Accepts<GetWarmUpSetsRequest>()
      .Produces<List<WarmUpSetRecord>>(200, "application/json")
      .ProducesProblem(400)
      .ProducesProblem(404));
  }

  public override async Task<Results<Ok<List<WarmUpSetRecord>>, NotFound, ProblemHttpResult>>
    ExecuteAsync(GetWarmUpSetsRequest request, CancellationToken ct)
  {
    var lift = Lift.FromName(request.Lift!, ignoreCase: true);
    var result = await mediator.Send(new GetWarmUpSetsQuery(FamilyMemberId.From(request.FamilyMemberId), lift, request.ExtraSteps), ct);

    return result.ToGetByIdResult(Map.FromEntity);
  }
}

public class GetWarmUpSetsRequest
{
  public const string Route = "/FamilyMembers/{FamilyMemberId:int}/WorkWeights/{Lift}/WarmUp";
  public static string BuildRoute(int familyMemberId, string lift) => Route.BuildRoute(familyMemberId, lift);

  public int FamilyMemberId { get; set; }
  public string? Lift { get; set; }

  /// <summary>Extra intermediate sets beyond the default cap of four (0-2). Bound from the query string.</summary>
  public int ExtraSteps { get; set; }
}

public class GetWarmUpSetsValidator : Validator<GetWarmUpSetsRequest>
{
  public GetWarmUpSetsValidator()
  {
    RuleFor(x => x.FamilyMemberId)
      .GreaterThan(0);

    RuleFor(x => x.Lift)
      .NotEmpty()
      .MustBeAKnownLift();

    RuleFor(x => x.ExtraSteps)
      .InclusiveBetween(0, WarmUpCalculator.MaxExtraSteps);
  }
}

public sealed class GetWarmUpSetsMapper
  : Mapper<GetWarmUpSetsRequest, List<WarmUpSetRecord>, IReadOnlyList<WarmUpSet>>
{
  public override List<WarmUpSetRecord> FromEntity(IReadOnlyList<WarmUpSet> e)
    => e.Select(s => new WarmUpSetRecord(s.WeightKg.Value, s.Reps, s.Sets, s.PlatesPerSide.ToList())).ToList();
}
