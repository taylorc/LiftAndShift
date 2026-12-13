using LiftAndShift.Core.FamilyMemberAggregate;
using LiftAndShift.UseCases.WorkoutSessions;
using LiftAndShift.UseCases.WorkoutSessions.List;

namespace LiftAndShift.Infrastructure.Data.Queries;

public class ListWorkoutSessionsQueryService(AppDbContext db) : IListWorkoutSessionsQueryService
{
  public async Task<UseCases.PagedResult<WorkoutSessionSummaryDto>> ListAsync(FamilyMemberId familyMemberId, int page, int perPage)
  {
    var query = db.WorkoutSessions.Where(session => session.FamilyMemberId == familyMemberId);

    var sessions = await query
      .OrderByDescending(session => session.PerformedOn)
      .ThenByDescending(session => session.Id)
      .Skip((page - 1) * perPage)
      .Take(perPage)
      .Include(session => session.LoggedSets)
      .AsNoTracking()
      .ToListAsync();

    var items = sessions
      .Select(session => new WorkoutSessionSummaryDto(
        session.Id,
        session.FamilyMemberId,
        session.Workout,
        session.TrainingPhase,
        session.PerformedOn,
        session.LoggedSets.OrderBy(set => set.Lift.Value).ThenBy(set => set.SetNumber).Select(LoggedSetDto.FromEntity).ToList(),
        session.Notes))
      .ToList();

    int totalCount = await query.CountAsync();
    int totalPages = (int)Math.Ceiling(totalCount / (double)perPage);
    var result = new UseCases.PagedResult<WorkoutSessionSummaryDto>(items, page, perPage, totalCount, totalPages);

    return result;
  }
}
