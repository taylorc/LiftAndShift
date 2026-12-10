using System.ComponentModel.DataAnnotations;
using LiftAndShift.Core.BodyMetricAggregate;
using LiftAndShift.Core.FamilyMemberAggregate;
using LiftAndShift.Core.WorkWeightAggregate;
using LiftAndShift.UseCases.BodyMetrics;
using LiftAndShift.UseCases.BodyMetrics.Update;
using LiftAndShift.Web.Extensions;
using FluentValidation;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LiftAndShift.Web.BodyMetrics;

public class Update(IMediator mediator)
  : Endpoint<UpdateBodyMetricRequest,
             Results<Ok<BodyMetricRecord>,
                     NotFound,
                     ProblemHttpResult>,
             UpdateBodyMetricMapper>
{
  public override void Configure()
  {
    Put(UpdateBodyMetricRequest.Route);
    AllowAnonymous();

    Summary(s =>
    {
      s.Summary = "Correct a bodyweight entry";
      s.Description = "Replaces the date and weight of a family member's logged bodyweight entry, e.g. to fix a data entry mistake.";
      s.ExampleRequest = new UpdateBodyMetricRequest
      {
        FamilyMemberId = 1,
        BodyMetricId = 1,
        RecordedOn = new DateOnly(2026, 10, 12),
        BodyWeightKg = 82.5m
      };

      s.Responses[200] = "Bodyweight entry corrected successfully";
      s.Responses[400] = "Invalid input (non-positive weight)";
      s.Responses[404] = "Bodyweight entry not found for this family member";
    });

    Tags("BodyMetrics");

    Description(builder => builder
      .Accepts<UpdateBodyMetricRequest>("application/json")
      .Produces<BodyMetricRecord>(200, "application/json")
      .ProducesProblem(400)
      .ProducesProblem(404));
  }

  public override async Task<Results<Ok<BodyMetricRecord>, NotFound, ProblemHttpResult>>
    ExecuteAsync(UpdateBodyMetricRequest request, CancellationToken ct)
  {
    var result = await mediator.Send(
      new UpdateBodyMetricCommand(
        FamilyMemberId.From(request.FamilyMemberId),
        BodyMetricId.From(request.BodyMetricId),
        request.RecordedOn,
        WeightKg.From(request.BodyWeightKg)),
      ct);

    return result.ToUpdateResult(Map.FromEntity);
  }
}

public class UpdateBodyMetricRequest
{
  public const string Route = "/FamilyMembers/{FamilyMemberId:int}/BodyMetrics/{BodyMetricId:int}";
  public static string BuildRoute(int familyMemberId, int bodyMetricId) => Route.BuildRoute(familyMemberId, bodyMetricId);

  public int FamilyMemberId { get; set; }
  public int BodyMetricId { get; set; }

  [Required]
  public DateOnly RecordedOn { get; set; }

  [Required]
  public decimal BodyWeightKg { get; set; }
}

public class UpdateBodyMetricValidator : Validator<UpdateBodyMetricRequest>
{
  public UpdateBodyMetricValidator()
  {
    RuleFor(x => x.FamilyMemberId).GreaterThan(0);
    RuleFor(x => x.BodyMetricId).GreaterThan(0);
    RuleFor(x => x.BodyWeightKg).GreaterThan(0);
  }
}

public sealed class UpdateBodyMetricMapper
  : Mapper<UpdateBodyMetricRequest, BodyMetricRecord, BodyMetricDto>
{
  public override BodyMetricRecord FromEntity(BodyMetricDto e) => BodyMetricRecord.FromDto(e);
}
