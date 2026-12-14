using System.Net.Http.Json;
using LiftAndShift.Infrastructure.Data;
using LiftAndShift.Web.FamilyMembers;
using LiftAndShift.Web.WorkoutSessions;
using LiftAndShift.Web.WorkWeights;

namespace LiftAndShift.FunctionalTests.ApiEndpoints;

[Collection("Sequential")]
public class WarmUpApiEndpointsTests(CustomWebApplicationFactory<Program> factory) : IClassFixture<CustomWebApplicationFactory<Program>>
{
  private readonly HttpClient _client = factory.CreateClient();
  private static readonly DateOnly TestPerformedOn = new(2026, 9, 21);

  private async Task<int> CreateFamilyMemberAsync(string name, string pin)
  {
    var response = await _client.PostAsJsonAsync(CreateFamilyMemberRequest.Route, new { Name = name, Pin = pin });
    response.EnsureSuccessStatusCode();
    var created = await response.Content.ReadFromJsonAsync<CreateFamilyMemberResponse>();
    return created!.Id;
  }

  private async Task RampAsync(int familyMemberId, string lift, int finalSetNumber = 3)
  {
    var response = await _client.PostAsJsonAsync(CompleteRampRequest.BuildRoute(familyMemberId, lift), new { FinalSetNumber = finalSetNumber });
    response.EnsureSuccessStatusCode();
  }

  private async Task<decimal> GetCurrentWorkWeightAsync(int familyMemberId, string lift)
  {
    var workWeight = await _client.GetAndDeserializeAsync<WorkWeightRecord>(GetWorkWeightRequest.BuildRoute(familyMemberId, lift));
    return workWeight.WeightKg;
  }

  private async Task LogSuccessfulWorkoutASessionAsync(int familyMemberId)
  {
    var squatWeightKg = await GetCurrentWorkWeightAsync(familyMemberId, "Squat");
    var pressWeightKg = await GetCurrentWorkWeightAsync(familyMemberId, "Press");
    var deadliftWeightKg = await GetCurrentWorkWeightAsync(familyMemberId, "Deadlift");

    var response = await _client.PostAsJsonAsync(LogWorkoutSessionRequest.BuildRoute(familyMemberId), new
    {
      Workout = "A",
      PerformedOn = TestPerformedOn,
      LoggedLifts = new object[]
      {
        new { Lift = "Squat", WeightKg = squatWeightKg, RepsPerSet = new[] { 5, 5, 5 } },
        new { Lift = "Press", WeightKg = pressWeightKg, RepsPerSet = new[] { 5, 5, 5 } },
        new { Lift = "Deadlift", WeightKg = deadliftWeightKg, RepsPerSet = new[] { 5 } }
      }
    });
    response.EnsureSuccessStatusCode();
  }

  [Fact]
  public async Task ReturnsTheCorrectLadderForARampedLift()
  {
    int familyMemberId = await CreateFamilyMemberAsync("Sana", "1111");
    await RampAsync(familyMemberId, "Squat"); // 30kg

    var warmUpSets = await _client.GetAndDeserializeAsync<List<WarmUpSetRecord>>(GetWarmUpSetsRequest.BuildRoute(familyMemberId, "Squat"));

    // top target 0.9 * 30 = 27, rounded to 25: the empty bar for 2 x 5, then one step
    warmUpSets.Select(s => (s.WeightKg, s.Reps, s.Sets)).ShouldBe([(20m, 5, 2), (25m, 5, 1)]);
    warmUpSets[0].PlatesPerSide.ShouldBeEmpty();
    warmUpSets[1].PlatesPerSide.ShouldBe([2.5m]);
  }

  [Fact]
  public async Task ExtraStepsAddIntermediateSets()
  {
    int familyMemberId = await CreateFamilyMemberAsync("Viktor", "4444");
    await RampAsync(familyMemberId, "Squat", finalSetNumber: 20); // 20 + 19 * 5 = 115kg

    var defaultSets = await _client.GetAndDeserializeAsync<List<WarmUpSetRecord>>(GetWarmUpSetsRequest.BuildRoute(familyMemberId, "Squat"));
    var extraSets = await _client.GetAndDeserializeAsync<List<WarmUpSetRecord>>(GetWarmUpSetsRequest.BuildRoute(familyMemberId, "Squat") + "?extraSteps=2");

    defaultSets.Count.ShouldBe(5); // start + 4
    extraSets.Count.ShouldBe(7); // start + 6
  }

  [Theory]
  [InlineData(-1)]
  [InlineData(3)]
  public async Task ReturnsBadRequestGivenExtraStepsOutOfRange(int extraSteps)
  {
    int familyMemberId = await CreateFamilyMemberAsync("Wen", "5555");
    await RampAsync(familyMemberId, "Squat");

    var response = await _client.GetAsync(GetWarmUpSetsRequest.BuildRoute(familyMemberId, "Squat") + $"?extraSteps={extraSteps}", TestContext.Current.CancellationToken);

    response.StatusCode.ShouldBe(System.Net.HttpStatusCode.BadRequest);
  }

  [Fact]
  public async Task LatPulldownLadderHasNoPlates()
  {
    int familyMemberId = await CreateFamilyMemberAsync("Xena", "6666");
    await RampAsync(familyMemberId, "LatPulldown", finalSetNumber: 9); // 20 + 8 * 5 = 60kg

    var warmUpSets = await _client.GetAndDeserializeAsync<List<WarmUpSetRecord>>(GetWarmUpSetsRequest.BuildRoute(familyMemberId, "LatPulldown"));

    warmUpSets.Select(s => s.WeightKg).ShouldBe([20m, 30m, 45m, 55m]);
    warmUpSets.ShouldAllBe(s => s.PlatesPerSide.Count == 0);
  }

  [Fact]
  public async Task ReturnsNotFoundGivenLiftNotYetRamped()
  {
    int familyMemberId = await CreateFamilyMemberAsync("Tomas", "2222");

    _ = await _client.GetAndEnsureNotFoundAsync(GetWarmUpSetsRequest.BuildRoute(familyMemberId, "Squat"));
  }

  [Fact]
  public async Task ReturnsNotFoundGivenNonexistentFamilyMember()
  {
    _ = await _client.GetAndEnsureNotFoundAsync(GetWarmUpSetsRequest.BuildRoute(1_000_000, "Squat"));
  }

  [Fact]
  public async Task ReflectsWorkWeightAfterProgression()
  {
    int familyMemberId = await CreateFamilyMemberAsync("Uma", "3333");
    await RampAsync(familyMemberId, "Squat"); // 30kg
    await RampAsync(familyMemberId, "Press");
    await RampAsync(familyMemberId, "Deadlift");

    var beforeWarmUpSets = await _client.GetAndDeserializeAsync<List<WarmUpSetRecord>>(GetWarmUpSetsRequest.BuildRoute(familyMemberId, "Squat"));
    beforeWarmUpSets[^1].WeightKg.ShouldBe(25); // 0.9 * 30 = 27 -> 25

    await LogSuccessfulWorkoutASessionAsync(familyMemberId); // Squat progresses from 30kg to 35kg

    var afterWarmUpSets = await _client.GetAndDeserializeAsync<List<WarmUpSetRecord>>(GetWarmUpSetsRequest.BuildRoute(familyMemberId, "Squat"));
    afterWarmUpSets[^1].WeightKg.ShouldBe(30); // 0.9 * 35 = 31.5 -> 30
  }
}
