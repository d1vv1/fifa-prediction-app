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
public class CategoriesController : ControllerBase
{
    private readonly FifaDbContext _dbContext;
    private readonly IMemoryCache _cache;
    public const string CategoriesCacheKey = "categories_all";

    public CategoriesController(FifaDbContext dbContext, IMemoryCache cache)
    {
        _dbContext = dbContext;
        _cache = cache;
    }

    [HttpGet]
    public async Task<IActionResult> GetCategories()
    {
        var employee = await GetCurrentEmployeeAsync();
        if (employee == null) return Unauthorized();

        // 1. Fetch categories from cache (or DB if missed)
        var categories = await _cache.GetOrCreateAsync(CategoriesCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2); // Categories change very rarely
            return await _dbContext.Categories
                .AsNoTracking()
                .OrderBy(c => c.Id)
                .ToListAsync();
        }) ?? new List<Category>();

        // 2. Fetch employee's specific category votes from DB (user-specific, not cached)
        var userVotes = await _dbContext.CategoryVotes
            .AsNoTracking()
            .Where(v => v.EmployeeId == employee.Id)
            .ToDictionaryAsync(v => v.CategoryId);

        // 3. Map to DTOs in-memory
        var result = categories.Select(c =>
        {
            userVotes.TryGetValue(c.Id, out var vote);

            var voteDto = vote != null 
                ? new CategoryVoteDto(vote.Id, vote.PredictedAnswer, vote.IsCorrect, vote.PointsAwarded, vote.VotedAt) 
                : null;

            return new CategoryDto(
                c.Id,
                c.Name,
                c.Description,
                c.AnswerType,
                c.PointsValue,
                c.LockAtUtc,
                c.CorrectAnswer,
                c.ResolvedAt,
                c.IsLocked,
                voteDto
            );
        }).ToList();

        return Ok(result);
    }

    [HttpPost("{id}/vote")]
    public async Task<IActionResult> PlaceVote(int id, [FromBody] PlaceCategoryVoteRequest request)
    {
        var employee = await GetCurrentEmployeeAsync();
        if (employee == null) return Unauthorized();

        // Fetch category (check DB directly for mutate safety)
        var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id);
        if (category == null) return NotFound(new { Message = "Category not found." });

        if (category.IsLocked)
        {
            return BadRequest(new { Message = "Voting is locked. The tournament or group stage has started." });
        }

        if (category.ResolvedAt != null)
        {
            return BadRequest(new { Message = "Voting is locked. This category is already resolved." });
        }

        if (string.IsNullOrWhiteSpace(request.PredictedAnswer))
        {
            return BadRequest(new { Message = "Prediction cannot be empty." });
        }

        string answer = request.PredictedAnswer.Trim();

        // If the category expects a Team, validate that the team exists in our DB
        if (string.Equals(category.AnswerType, "Team", StringComparison.OrdinalIgnoreCase))
        {
            var teamExists = await _dbContext.Teams.AnyAsync(t => 
                string.Equals(t.Name, answer, StringComparison.OrdinalIgnoreCase) || 
                string.Equals(t.Code, answer, StringComparison.OrdinalIgnoreCase));
            
            if (!teamExists)
            {
                return BadRequest(new { Message = $"'{answer}' is not a valid team. Please select a valid country participating in the World Cup." });
            }
        }

        var existingVote = await _dbContext.CategoryVotes
            .FirstOrDefaultAsync(v => v.EmployeeId == employee.Id && v.CategoryId == id);

        if (existingVote == null)
        {
            var newVote = new CategoryVote
            {
                EmployeeId = employee.Id,
                CategoryId = id,
                PredictedAnswer = answer,
                VotedAt = DateTimeOffset.UtcNow
            };
            await _dbContext.CategoryVotes.AddAsync(newVote);
        }
        else
        {
            existingVote.PredictedAnswer = answer;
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
