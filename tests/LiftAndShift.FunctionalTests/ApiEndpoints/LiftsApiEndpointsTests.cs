using LiftAndShift.Web.Lifts;

namespace LiftAndShift.FunctionalTests.ApiEndpoints;

[Collection("Sequential")]
public class LiftsApiEndpointsTests(CustomWebApplicationFactory<Program> factory) : IClassFixture<CustomWebApplicationFactory<Program>>
{
  private readonly HttpClient _client = factory.CreateClient();

  [Fact]
  public async Task ListsAllSixLiftsWithTheirOpeningWeightAndIncrement()
  {
    var lifts = await _client.GetAndDeserializeAsync<List<LiftRecord>>("/Lifts");

    lifts.Count.ShouldBe(6);

    var deadlift = lifts.Single(l => l.Name == "Deadlift");
    deadlift.OpeningWeightKg.ShouldBe(70);
    deadlift.IncrementKg.ShouldBe(10);
    deadlift.WorkSetCount.ShouldBe(1);

    var squat = lifts.Single(l => l.Name == "Squat");
    squat.OpeningWeightKg.ShouldBe(20);
    squat.IncrementKg.ShouldBe(5);
    squat.WorkSetCount.ShouldBe(3);
    squat.UsesPlates.ShouldBeTrue();

    lifts.Single(l => l.Name == "LatPulldown").UsesPlates.ShouldBeFalse();
  }

  [Fact]
  public async Task ReturnsTheWeightAndPlatesForARampSet()
  {
    var rampSet = await _client.GetAndDeserializeAsync<RampSetRecord>(GetRampSetRequest.BuildRoute("Deadlift", 3));

    rampSet.SetNumber.ShouldBe(3);
    rampSet.WeightKg.ShouldBe(90);
    rampSet.PlatesPerSide.ShouldBe([25m, 10m]);
  }

  [Fact]
  public async Task ARampSetForAStackMachineHasNoPlates()
  {
    var rampSet = await _client.GetAndDeserializeAsync<RampSetRecord>(GetRampSetRequest.BuildRoute("LatPulldown", 4));

    rampSet.WeightKg.ShouldBe(35);
    rampSet.PlatesPerSide.ShouldBeEmpty();
  }

  [Theory]
  [InlineData("Squat", 0)]
  [InlineData("Squat", -1)]
  [InlineData("Squat", 101)]
  [InlineData("Nonsense", 1)]
  public async Task ReturnsBadRequestForAnInvalidRampSet(string lift, int setNumber)
  {
    var response = await _client.GetAsync(GetRampSetRequest.BuildRoute(lift, setNumber), TestContext.Current.CancellationToken);

    response.StatusCode.ShouldBe(System.Net.HttpStatusCode.BadRequest);
  }
}
