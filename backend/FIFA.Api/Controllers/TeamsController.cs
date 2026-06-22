using FIFA.Api.Data;
using FIFA.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FIFA.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class TeamsController : ControllerBase
{
    private readonly FifaDbContext _dbContext;

    public TeamsController(FifaDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> GetTeams()
    {
        var teams = await _dbContext.Teams
            .OrderBy(t => t.Group)
            .ThenBy(t => t.Name)
            .Select(t => new TeamDto(t.Id, t.ExternalId, t.Name, t.Code, t.FlagUrl, t.Group))
            .ToListAsync();

        return Ok(teams);
    }
}
