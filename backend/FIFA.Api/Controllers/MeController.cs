using System.Security.Claims;
using FIFA.Api.Data;
using FIFA.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FIFA.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class MeController : ControllerBase
{
    private readonly FifaDbContext _dbContext;

    public MeController(FifaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetProfile()
    {
        var objectId = User.FindFirst("oid")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(objectId))
        {
            return Unauthorized();
        }

        var employee = await _dbContext.Employees
            .Include(e => e.MatchVotes)
            .Include(e => e.CategoryVotes)
            .FirstOrDefaultAsync(e => e.EntraObjectId == objectId);

        if (employee == null)
        {
            return NotFound(new { Message = "Employee profile not found." });
        }

        int totalMatchPoints = employee.MatchVotes.Sum(v => v.PointsAwarded);
        int totalCategoryPoints = employee.CategoryVotes.Sum(v => v.PointsAwarded);
        int correctMatches = employee.MatchVotes.Count(v => v.IsCorrect == true);
        int correctCategories = employee.CategoryVotes.Count(v => v.IsCorrect == true);
        int totalVotes = employee.MatchVotes.Count + employee.CategoryVotes.Count;

        var profile = new UserProfileDto(
            employee.Id,
            employee.DisplayName,
            employee.Email,
            employee.AvatarUrl,
            employee.IsAdmin,
            totalMatchPoints,
            totalCategoryPoints,
            totalMatchPoints + totalCategoryPoints,
            correctMatches,
            correctCategories,
            totalVotes
        );

        return Ok(profile);
    }
}
