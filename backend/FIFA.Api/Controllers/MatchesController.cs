using System.Security.Claims;
using FIFA.Api.Data;
using FIFA.Api.DTOs;
using FIFA.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace FIFA.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class MatchesController : ControllerBase
{
    private readonly FifaDbContext _dbContext;
    private readonly IMemoryCache _cache;
    public const string MatchesCacheKey = "matches_all";

    public MatchesController(FifaDbContext dbContext, IMemoryCache cache)
    {
        _dbContext = dbContext;
        _cache = cache;
    }

    [HttpGet]
    public async Task<IActionResult> GetMatches([FromQuery] string? status, [FromQuery] string? stage)
    {
        var employee = await GetCurrentEmployeeAsync();
        if (employee == null) return Unauthorized();

        // 1. Fetch matches from cache (or DB if missed)
        var matches = await _cache.GetOrCreateAsync(MatchesCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
            return await _dbContext.Matches
                .AsNoTracking()
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .ToListAsync();
        }) ?? new List<Match>();

        // 2. Fetch employee's votes from DB (user-specific, not cached)
        var userVotes = await _dbContext.MatchVotes
            .AsNoTracking()
            .Where(v => v.EmployeeId == employee.Id)
            .ToDictionaryAsync(v => v.MatchId);

        // 3. Apply filters in-memory
        var filteredMatches = matches.AsEnumerable();

        if (!string.IsNullOrEmpty(status))
        {
            if (string.Equals(status, "upcoming", StringComparison.OrdinalIgnoreCase))
            {
                filteredMatches = filteredMatches.Where(m => m.Status != "FINISHED" && m.KickoffUtc > DateTimeOffset.UtcNow);
            }
            else if (string.Equals(status, "finished", StringComparison.OrdinalIgnoreCase))
            {
                filteredMatches = filteredMatches.Where(m => m.Status == "FINISHED");
            }
            else if (string.Equals(status, "live", StringComparison.OrdinalIgnoreCase))
            {
                filteredMatches = filteredMatches.Where(m => m.Status == "LIVE" || (m.Status != "FINISHED" && m.KickoffUtc <= DateTimeOffset.UtcNow));
            }
        }

        if (!string.IsNullOrEmpty(stage))
        {
            filteredMatches = filteredMatches.Where(m => string.Equals(m.Stage, stage, StringComparison.OrdinalIgnoreCase));
        }

        // Order by kickoff time. If finished status, descending. Otherwise ascending.
        if (string.Equals(status, "finished", StringComparison.OrdinalIgnoreCase))
        {
            filteredMatches = filteredMatches.OrderByDescending(m => m.KickoffUtc);
        }
        else
        {
            filteredMatches = filteredMatches.OrderBy(m => m.KickoffUtc);
        }

        // 4. Map to DTOs in-memory
        var result = filteredMatches.Select(m =>
        {
            userVotes.TryGetValue(m.Id, out var vote);
            
            var homeTeamDto = new TeamDto(m.HomeTeam.Id, m.HomeTeam.ExternalId, m.HomeTeam.Name, m.HomeTeam.Code, m.HomeTeam.FlagUrl, m.HomeTeam.Group);
            var awayTeamDto = new TeamDto(m.AwayTeam.Id, m.AwayTeam.ExternalId, m.AwayTeam.Name, m.AwayTeam.Code, m.AwayTeam.FlagUrl, m.AwayTeam.Group);

            var voteDto = vote != null 
                ? new MatchVoteDto(vote.Id, vote.PredictedResult, vote.IsCorrect, vote.PointsAwarded, vote.VotedAt) 
                : null;

            return new MatchDto(
                m.Id,
                m.ExternalId,
                homeTeamDto,
                awayTeamDto,
                m.Stage,
                m.Group,
                m.KickoffUtc,
                m.HomeScore,
                m.AwayScore,
                m.Result,
                m.Status,
                m.PointsValue,
                m.IsLocked,
                voteDto
            );
        }).ToList();

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetMatch(int id)
    {
        var employee = await GetCurrentEmployeeAsync();
        if (employee == null) return Unauthorized();

        var matches = await _cache.GetOrCreateAsync(MatchesCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30);
            return await _dbContext.Matches
                .AsNoTracking()
                .Include(m => m.HomeTeam)
                .Include(m => m.AwayTeam)
                .ToListAsync();
        }) ?? new List<Match>();

        var match = matches.FirstOrDefault(m => m.Id == id);
        if (match == null) return NotFound();

        var vote = await _dbContext.MatchVotes
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.EmployeeId == employee.Id && v.MatchId == id);

        var homeTeamDto = new TeamDto(match.HomeTeam.Id, match.HomeTeam.ExternalId, match.HomeTeam.Name, match.HomeTeam.Code, match.HomeTeam.FlagUrl, match.HomeTeam.Group);
        var awayTeamDto = new TeamDto(match.AwayTeam.Id, match.AwayTeam.ExternalId, match.AwayTeam.Name, match.AwayTeam.Code, match.AwayTeam.FlagUrl, match.AwayTeam.Group);

        var voteDto = vote != null 
            ? new MatchVoteDto(vote.Id, vote.PredictedResult, vote.IsCorrect, vote.PointsAwarded, vote.VotedAt) 
            : null;

        var result = new MatchDto(
            match.Id,
            match.ExternalId,
            homeTeamDto,
            awayTeamDto,
            match.Stage,
            match.Group,
            match.KickoffUtc,
            match.HomeScore,
            match.AwayScore,
            match.Result,
            match.Status,
            match.PointsValue,
            match.IsLocked,
            voteDto
        );

        return Ok(result);
    }

    [HttpPost("{id}/vote")]
    public async Task<IActionResult> PlaceVote(int id, [FromBody] PlaceMatchVoteRequest request)
    {
        var employee = await GetCurrentEmployeeAsync();
        if (employee == null) return Unauthorized();

        var match = await _dbContext.Matches.FirstOrDefaultAsync(m => m.Id == id);
        if (match == null) return NotFound(new { Message = "Match not found." });

        if (match.IsLocked)
        {
            return BadRequest(new { Message = "Voting is locked. This match has already started." });
        }

        if (match.Status == "FINISHED" || match.Status == "LIVE")
        {
            return BadRequest(new { Message = "Voting is locked. This match is active or finished." });
        }

        // Validate prediction
        if (!string.Equals(request.PredictedResult, "Home", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(request.PredictedResult, "Away", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(request.PredictedResult, "Draw", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { Message = "Invalid predicted result. Must be 'Home', 'Away', or 'Draw'." });
        }

        // Normalize string case
        string predictedResult = request.PredictedResult.Substring(0, 1).ToUpper() + request.PredictedResult.Substring(1).ToLower();

        var existingVote = await _dbContext.MatchVotes
            .FirstOrDefaultAsync(v => v.EmployeeId == employee.Id && v.MatchId == id);

        if (existingVote == null)
        {
            var newVote = new MatchVote
            {
                EmployeeId = employee.Id,
                MatchId = id,
                PredictedResult = predictedResult,
                VotedAt = DateTimeOffset.UtcNow
            };
            await _dbContext.MatchVotes.AddAsync(newVote);
        }
        else
        {
            existingVote.PredictedResult = predictedResult;
            existingVote.VotedAt = DateTimeOffset.UtcNow;
            existingVote.IsCorrect = null;
            existingVote.PointsAwarded = 0;
        }

        await _dbContext.SaveChangesAsync();
        return Ok(new { Message = "Vote placed successfully." });
    }

    private async Task<Employee?> GetCurrentEmployeeAsync()
    {
        var objectId = User.FindFirst("oid")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(objectId)) return null;
        return await _dbContext.Employees.FirstOrDefaultAsync(e => e.EntraObjectId == objectId);
    }
}
