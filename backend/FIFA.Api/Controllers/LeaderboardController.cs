using FIFA.Api.Data;
using FIFA.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace FIFA.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class LeaderboardController : ControllerBase
{
    private readonly FifaDbContext _dbContext;
    private readonly IMemoryCache _cache;

    public LeaderboardController(FifaDbContext dbContext, IMemoryCache cache)
    {
        _dbContext = dbContext;
        _cache = cache;
    }

    [HttpGet]
    public async Task<IActionResult> GetLeaderboard([FromQuery] string? filter, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 100) pageSize = 50;

        filter = filter?.Trim().ToLowerInvariant() ?? "all";
        string cacheKey = $"leaderboard_{filter}";

        // Fetch rank entries from cache (or construct fresh if missed)
        var entries = await _cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(15); // short cache duration to balance correctness and speed

            // Fetch data from database
            var employeeStatsQuery = _dbContext.Employees
                .Select(e => new
                {
                    Employee = e,
                    
                    // Matches
                    MatchPoints = e.MatchVotes.Sum(v => v.PointsAwarded),
                    CorrectMatches = e.MatchVotes.Count(v => v.IsCorrect == true),
                    EarliestMatchVote = e.MatchVotes
                        .Where(v => v.IsCorrect == true)
                        .Select(v => (DateTimeOffset?)v.VotedAt)
                        .Min(),

                    // Categories
                    CategoryPoints = e.CategoryVotes.Sum(v => v.PointsAwarded),
                    CorrectCategories = e.CategoryVotes.Count(v => v.IsCorrect == true),
                    EarliestCategoryVote = e.CategoryVotes
                        .Where(v => v.IsCorrect == true)
                        .Select(v => (DateTimeOffset?)v.VotedAt)
                        .Min(),

                    // Group Expert Categories (Category name contains "Group" and "Winner")
                    GroupCategoryPoints = e.CategoryVotes
                        .Where(v => v.Category.Name.Contains("Group") && v.Category.Name.Contains("Winner"))
                        .Sum(v => v.PointsAwarded),
                    CorrectGroupCategories = e.CategoryVotes
                        .Where(v => v.Category.Name.Contains("Group") && v.Category.Name.Contains("Winner") && v.IsCorrect == true)
                        .Count(),
                    EarliestGroupCategoryVote = e.CategoryVotes
                        .Where(v => v.Category.Name.Contains("Group") && v.Category.Name.Contains("Winner") && v.IsCorrect == true)
                        .Select(v => (DateTimeOffset?)v.VotedAt)
                        .Min()
                });

            var statsList = await employeeStatsQuery.ToListAsync();

            // Map and apply filters in memory
            var intermediate = statsList.Select(s =>
            {
                int totalPoints = 0;
                int correctPredictions = 0;
                DateTimeOffset? earliestCorrectVote = null;

                switch (filter)
                {
                    case "matches":
                        totalPoints = s.MatchPoints;
                        correctPredictions = s.CorrectMatches;
                        earliestCorrectVote = s.EarliestMatchVote;
                        break;
                    case "categories":
                        totalPoints = s.CategoryPoints;
                        correctPredictions = s.CorrectCategories;
                        earliestCorrectVote = s.EarliestCategoryVote;
                        break;
                    case "group-expert":
                        totalPoints = s.MatchPoints + s.GroupCategoryPoints;
                        correctPredictions = s.CorrectMatches + s.CorrectGroupCategories;
                        
                        if (s.EarliestMatchVote != null && s.EarliestGroupCategoryVote != null)
                            earliestCorrectVote = s.EarliestMatchVote < s.EarliestGroupCategoryVote ? s.EarliestMatchVote : s.EarliestGroupCategoryVote;
                        else
                            earliestCorrectVote = s.EarliestMatchVote ?? s.EarliestGroupCategoryVote;
                        break;
                    case "all":
                    default:
                        totalPoints = s.MatchPoints + s.CategoryPoints;
                        correctPredictions = s.CorrectMatches + s.CorrectCategories;
                        
                        if (s.EarliestMatchVote != null && s.EarliestCategoryVote != null)
                            earliestCorrectVote = s.EarliestMatchVote < s.EarliestCategoryVote ? s.EarliestMatchVote : s.EarliestCategoryVote;
                        else
                            earliestCorrectVote = s.EarliestMatchVote ?? s.EarliestCategoryVote;
                        break;
                }

                return new
                {
                    s.Employee,
                    TotalPoints = totalPoints,
                    CorrectPredictions = correctPredictions,
                    EarliestCorrectVote = earliestCorrectVote
                };
            }).ToList();

            // Order by total points DESC, then by earliest correct vote ASC (nulls last)
            var sorted = intermediate
                .OrderByDescending(x => x.TotalPoints)
                .ThenBy(x => x.EarliestCorrectVote == null)
                .ThenBy(x => x.EarliestCorrectVote)
                .ThenBy(x => x.Employee.DisplayName)
                .ToList();

            // Assign ranks with joint tie handling (e.g. 1, 2, 2, 4)
            int currentRank = 1;
            var rankList = new List<LeaderboardEntryDto>();
            for (int i = 0; i < sorted.Count; i++)
            {
                var curr = sorted[i];
                if (i > 0)
                {
                    var prev = sorted[i - 1];
                    bool isTie = curr.TotalPoints == prev.TotalPoints && curr.EarliestCorrectVote == prev.EarliestCorrectVote;
                    if (!isTie)
                    {
                        currentRank = i + 1;
                    }
                }

                rankList.Add(new LeaderboardEntryDto(
                    currentRank,
                    curr.Employee.Id,
                    curr.Employee.DisplayName,
                    curr.Employee.Email,
                    curr.Employee.AvatarUrl,
                    curr.TotalPoints,
                    curr.CorrectPredictions,
                    curr.EarliestCorrectVote
                ));
            }

            return rankList;
        }) ?? new List<LeaderboardEntryDto>();

        // Apply pagination
        int totalCount = entries.Count;
        var pagedEntries = entries
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return Ok(new LeaderboardResponse(pagedEntries, totalCount, page, pageSize));
    }
}
