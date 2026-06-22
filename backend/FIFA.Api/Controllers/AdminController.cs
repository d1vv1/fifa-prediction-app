using System.Security.Claims;
using FIFA.Api.Data;
using FIFA.Api.DTOs;
using FIFA.Api.Models;
using FIFA.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace FIFA.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly FifaDbContext _dbContext;
    private readonly IMatchService _matchService;
    private readonly IScoringService _scoringService;
    private readonly IMemoryCache _cache;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        FifaDbContext dbContext,
        IMatchService matchService,
        IScoringService scoringService,
        IMemoryCache cache,
        ILogger<AdminController> logger)
    {
        _dbContext = dbContext;
        _matchService = matchService;
        _scoringService = scoringService;
        _cache = cache;
        _logger = logger;
    }

    [HttpPost("categories/{id}/resolve")]
    public async Task<IActionResult> ResolveCategory(int id, [FromBody] ResolveCategoryRequest request)
    {
        var employee = await GetCurrentEmployeeAsync();
        if (employee == null) return Unauthorized();
        if (!employee.IsAdmin) return StatusCode(StatusCodes.Status403Forbidden, new { Message = "Admin privileges required." });

        var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (category == null) return NotFound(new { Message = "Category not found." });

        if (string.IsNullOrWhiteSpace(request.CorrectAnswer))
        {
            return BadRequest(new { Message = "Correct answer cannot be empty." });
        }

        string answer = request.CorrectAnswer.Trim();

        // If Team category, validate team name/code exists in DB
        if (string.Equals(category.AnswerType, "Team", StringComparison.OrdinalIgnoreCase))
        {
            var teamExists = await _dbContext.Teams.AnyAsync(t => 
                string.Equals(t.Name, answer, StringComparison.OrdinalIgnoreCase) || 
                string.Equals(t.Code, answer, StringComparison.OrdinalIgnoreCase));
            
            if (!teamExists)
            {
                return BadRequest(new { Message = $"'{answer}' is not a valid team. Please input a valid country name or code." });
            }
        }

        category.CorrectAnswer = answer;
        await _dbContext.SaveChangesAsync();

        // Invalidate categories and leaderboards cache since prediction outcomes changed
        InvalidateAllCaches();

        // Run scoring
        try
        {
            await _scoringService.ScoreCategoryVotesAsync(id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to score category {CategoryId} after resolution", id);
            return StatusCode(500, new { Message = "Category resolved, but scoring failed. Contact administrator.", Details = ex.Message });
        }

        return Ok(new { Message = "Category resolved and votes scored successfully." });
    }

    [HttpPost("sync")]
    public async Task<IActionResult> ForceSync()
    {
        var employee = await GetCurrentEmployeeAsync();
        if (employee == null) return Unauthorized();
        if (!employee.IsAdmin) return StatusCode(StatusCodes.Status403Forbidden, new { Message = "Admin privileges required." });

        _logger.LogInformation("Admin {Email} force-triggered a data sync.", employee.Email);

        try
        {
            await _matchService.SeedCategoriesAsync();
            await _matchService.SyncTeamsAsync();
            await _matchService.SyncMatchesAndScoreAsync();

            // Invalidate all caches after complete sync
            InvalidateAllCaches();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Force sync failed.");
            return StatusCode(500, new { Message = "Sync failed.", Details = ex.Message });
        }

        return Ok(new { Message = "Sync complete. Teams, matches, and finished match results updated successfully." });
    }

    private void InvalidateAllCaches()
    {
        _cache.Remove("matches_all");
        _cache.Remove("categories_all");
        _cache.Remove("leaderboard_all");
        _cache.Remove("leaderboard_matches");
        _cache.Remove("leaderboard_categories");
        _cache.Remove("leaderboard_group-expert");
        _logger.LogInformation("Invalidated all in-memory caches after mutating action.");
    }

    private async Task<Employee?> GetCurrentEmployeeAsync()
    {
        var objectId = User.FindFirst("oid")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(objectId)) return null;
        return await _dbContext.Employees.FirstOrDefaultAsync(e => e.EntraObjectId == objectId);
    }
}
