using FIFA.Api.Data;
using FIFA.Api.DTOs;
using FIFA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FIFA.Api.Services;

public class MatchService : IMatchService
{
    private readonly FifaDbContext _dbContext;
    private readonly IFootballDataProvider _dataProvider;
    private readonly IScoringService _scoringService;
    private readonly ILogger<MatchService> _logger;

    public MatchService(
        FifaDbContext dbContext,
        IFootballDataProvider dataProvider,
        IScoringService scoringService,
        ILogger<MatchService> logger)
    {
        _dbContext = dbContext;
        _dataProvider = dataProvider;
        _scoringService = scoringService;
        _logger = logger;
    }

    public async Task SeedCategoriesAsync()
    {
        var env = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");
        var isDev = string.Equals(env, "Development", StringComparison.OrdinalIgnoreCase);

        if (await _dbContext.Categories.AnyAsync())
        {
            // Development bypass: if in Development, ensure lock dates are in the future for testing
            if (isDev)
            {
                var unresolvedCategories = await _dbContext.Categories
                    .Where(c => c.ResolvedAt == null && c.LockAtUtc <= DateTimeOffset.UtcNow)
                    .ToListAsync();
                if (unresolvedCategories.Count > 0)
                {
                    _logger.LogInformation("Development mode: Unlocking {Count} past categories by pushing lock dates to the future.", unresolvedCategories.Count);
                    foreach (var c in unresolvedCategories)
                    {
                        c.LockAtUtc = DateTimeOffset.UtcNow.AddDays(14);
                    }
                    await _dbContext.SaveChangesAsync();
                }
            }
            return;
        }

        _logger.LogInformation("Seeding tournament prediction categories...");

        // World Cup 2026 starts on June 11, 2026.
        // We'll set the lock time to June 11, 2026, 20:00:00 UTC, unless we're in Dev mode
        var tournamentStart = isDev
            ? DateTimeOffset.UtcNow.AddDays(14)
            : new DateTimeOffset(2026, 6, 11, 20, 0, 0, TimeSpan.Zero);

        var categories = new List<Category>
        {
            new()
            {
                Name = "World Cup Winner",
                Description = "Predict the overall winner of the FIFA World Cup 2026.",
                AnswerType = "Team",
                PointsValue = 10,
                LockAtUtc = tournamentStart
            },
            new()
            {
                Name = "Golden Boot",
                Description = "Predict the tournament's top goalscorer.",
                AnswerType = "Player",
                PointsValue = 8,
                LockAtUtc = tournamentStart
            },
            new()
            {
                Name = "Golden Glove",
                Description = "Predict the best goalkeeper of the tournament.",
                AnswerType = "Player",
                PointsValue = 8,
                LockAtUtc = tournamentStart
            },
            new()
            {
                Name = "Most Red Cards",
                Description = "Predict the team that will receive the most red cards.",
                AnswerType = "Team",
                PointsValue = 5,
                LockAtUtc = tournamentStart
            }
        };

        // Seed 12 Group Winner categories (A to L)
        for (char g = 'A'; g <= 'L'; g++)
        {
            categories.Add(new Category
            {
                Name = $"Group {g} Winner",
                Description = $"Predict the winner of Group {g}.",
                AnswerType = "Team",
                PointsValue = 5,
                LockAtUtc = tournamentStart
            });
        }

        await _dbContext.Categories.AddRangeAsync(categories);
        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Successfully seeded {Count} categories.", categories.Count);
    }

    private static string GetFlagUrl(string code)
    {
        var isoMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            {"MEX", "mx"}, {"RSA", "za"}, {"KOR", "kr"}, {"CZE", "cz"},
            {"CAN", "ca"}, {"BIH", "ba"}, {"QAT", "qa"}, {"SUI", "ch"},
            {"BRA", "br"}, {"MAR", "ma"}, {"HAI", "ht"}, {"SCO", "gb-sct"},
            {"USA", "us"}, {"PAR", "py"}, {"AUS", "au"}, {"TUR", "tr"},
            {"GER", "de"}, {"CUW", "cw"}, {"CIV", "ci"}, {"ECU", "ec"},
            {"NED", "nl"}, {"JPN", "jp"}, {"SWE", "se"}, {"TUN", "tn"},
            {"BEL", "be"}, {"EGY", "eg"}, {"IRN", "ir"}, {"NZL", "nz"},
            {"ESP", "es"}, {"CPV", "cv"}, {"KSA", "sa"}, {"URU", "uy"},
            {"FRA", "fr"}, {"SEN", "sn"}, {"IRQ", "iq"}, {"NOR", "no"},
            {"ARG", "ar"}, {"ALG", "dz"}, {"AUT", "at"}, {"JOR", "jo"},
            {"POR", "pt"}, {"COD", "cd"}, {"UZB", "uz"}, {"COL", "co"},
            {"ENG", "gb-eng"}, {"CRO", "hr"}, {"GHA", "gh"}, {"PAN", "pa"}
        };

        if (isoMap.TryGetValue(code, out var iso))
        {
            return $"https://flagcdn.com/w320/{iso}.png";
        }
        return "https://flagcdn.com/w320/un.png";
    }

    public async Task SyncTeamsAsync()
    {
        _logger.LogInformation("Syncing teams from football data provider...");
        var externalTeams = await _dataProvider.GetTeamsAsync();

        int addedCount = 0;
        int updatedCount = 0;

        foreach (var extTeam in externalTeams)
        {
            string tlaCode = extTeam.Tla ?? extTeam.Name[..Math.Min(3, extTeam.Name.Length)].ToUpper();

            // Try to find the team by ExternalId, or fallback to Code to handle transition from mock data
            var existingTeam = await _dbContext.Teams.FirstOrDefaultAsync(t => t.ExternalId == extTeam.Id)
                               ?? await _dbContext.Teams.FirstOrDefaultAsync(t => t.Code == tlaCode);
            
            // Clean up group name format from API if necessary (e.g. "GROUP_A" or "Group A")
            string? groupName = extTeam.Group;
            if (groupName != null && groupName.StartsWith("GROUP_", StringComparison.OrdinalIgnoreCase))
            {
                groupName = "Group " + groupName[^1];
            }

            string flagUrl = GetFlagUrl(tlaCode);

            if (existingTeam == null)
            {
                var newTeam = new Team
                {
                    ExternalId = extTeam.Id,
                    Name = extTeam.Name,
                    Code = tlaCode,
                    FlagUrl = flagUrl,
                    Group = groupName
                };
                await _dbContext.Teams.AddAsync(newTeam);
                addedCount++;
            }
            else
            {
                existingTeam.Name = extTeam.Name;
                existingTeam.ExternalId = extTeam.Id; // Update the ExternalId to synchronize with real API
                if (!string.IsNullOrEmpty(extTeam.Tla))
                {
                    existingTeam.Code = tlaCode;
                }
                existingTeam.FlagUrl = flagUrl;
                existingTeam.Group = groupName ?? existingTeam.Group;
                updatedCount++;
            }
        }

        if (addedCount > 0 || updatedCount > 0)
        {
            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("Teams sync complete. Added: {Added}, Updated: {Updated}", addedCount, updatedCount);
        }
        else
        {
            _logger.LogInformation("No team changes detected.");
        }
    }

    public async Task SyncMatchesAndScoreAsync()
    {
        _logger.LogInformation("Syncing matches from football data provider...");
        var externalMatches = await _dataProvider.GetMatchesAsync();

        // If we fetched real matches, clean up mock matches (IDs 1001-1010) and their votes
        var hasRealMatches = externalMatches.Any(m => m.Id < 1001 || m.Id > 1010);
        if (hasRealMatches)
        {
            var mockMatches = await _dbContext.Matches.Where(m => m.ExternalId >= 1001 && m.ExternalId <= 1010).ToListAsync();
            if (mockMatches.Count > 0)
            {
                _logger.LogInformation("Cleaning up {Count} mock matches and their votes from database since real matches are being synchronized.", mockMatches.Count);
                var mockMatchIds = mockMatches.Select(m => m.Id).ToList();
                var mockVotes = await _dbContext.MatchVotes.Where(v => mockMatchIds.Contains(v.MatchId)).ToListAsync();
                if (mockVotes.Count > 0)
                {
                    _dbContext.MatchVotes.RemoveRange(mockVotes);
                }
                _dbContext.Matches.RemoveRange(mockMatches);
                await _dbContext.SaveChangesAsync();
            }
        }

        // Load all teams to map by ExternalId
        var teamsMap = await _dbContext.Teams.ToDictionaryAsync(t => t.ExternalId, t => t.Id);

        int addedCount = 0;
        int updatedCount = 0;
        var matchesToScore = new List<int>();

        foreach (var extMatch in externalMatches)
        {
            // Ensure teams are seeded
            if (extMatch.HomeTeam.Id == null || extMatch.AwayTeam.Id == null)
            {
                _logger.LogWarning("Skipping external match {MatchId} because home or away team ID is null.", extMatch.Id);
                continue;
            }

            if (!teamsMap.TryGetValue(extMatch.HomeTeam.Id.Value, out int homeDbId))
            {
                _logger.LogWarning("Skipping match {MatchId}. Home team with ExternalId {ExtHomeId} not found in DB.", extMatch.Id, extMatch.HomeTeam.Id);
                continue;
            }

            if (!teamsMap.TryGetValue(extMatch.AwayTeam.Id.Value, out int awayDbId))
            {
                _logger.LogWarning("Skipping match {MatchId}. Away team with ExternalId {ExtAwayId} not found in DB.", extMatch.Id, extMatch.AwayTeam.Id);
                continue;
            }

            var existingMatch = await _dbContext.Matches.FirstOrDefaultAsync(m => m.ExternalId == extMatch.Id);

            // Map status values: TIMED / SCHEDULED -> SCHEDULED, IN_PLAY / PAUSED -> LIVE, FINISHED -> FINISHED
            string status = extMatch.Status.ToUpper() switch
            {
                "FINISHED" => "FINISHED",
                "IN_PLAY" or "PAUSED" or "LIVE" => "LIVE",
                _ => "SCHEDULED"
            };

            // Map winner result: HOME_TEAM -> Home, AWAY_TEAM -> Away, DRAW -> Draw
            string? result = null;
            if (status == "FINISHED")
            {
                result = extMatch.Score?.Winner switch
                {
                    "HOME_TEAM" => "Home",
                    "AWAY_TEAM" => "Away",
                    "DRAW" => "Draw",
                    _ => null
                };

                // Fallback scoring logic if winner is not populated but scores are
                if (result == null && extMatch.Score?.FullTime?.Home != null && extMatch.Score?.FullTime?.Away != null)
                {
                    int h = extMatch.Score.FullTime.Home.Value;
                    int a = extMatch.Score.FullTime.Away.Value;
                    result = h > a ? "Home" : (a > h ? "Away" : "Draw");
                }
            }

            // Map stage
            string stage = extMatch.Stage.Replace("_", " ");
            // Title case mapping: GROUP_STAGE -> Group Stage
            stage = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(stage.ToLower());

            string? group = extMatch.Group;
            if (group != null && group.StartsWith("GROUP_", StringComparison.OrdinalIgnoreCase))
            {
                group = "Group " + group[^1];
            }

            if (existingMatch == null)
            {
                var newMatch = new Match
                {
                    ExternalId = extMatch.Id,
                    HomeTeamId = homeDbId,
                    AwayTeamId = awayDbId,
                    Stage = stage,
                    Group = group,
                    KickoffUtc = extMatch.UtcDate,
                    HomeScore = extMatch.Score?.FullTime?.Home,
                    AwayScore = extMatch.Score?.FullTime?.Away,
                    Result = result,
                    Status = status,
                    PointsValue = 3 // default points
                };

                await _dbContext.Matches.AddAsync(newMatch);
                addedCount++;
            }
            else
            {
                bool wasFinishedBefore = existingMatch.Status == "FINISHED";
                
                existingMatch.HomeTeamId = homeDbId;
                existingMatch.AwayTeamId = awayDbId;
                existingMatch.Stage = stage;
                existingMatch.Group = group;
                existingMatch.KickoffUtc = extMatch.UtcDate;
                existingMatch.HomeScore = extMatch.Score?.FullTime?.Home ?? existingMatch.HomeScore;
                existingMatch.AwayScore = extMatch.Score?.FullTime?.Away ?? existingMatch.AwayScore;
                existingMatch.Result = result ?? existingMatch.Result;
                existingMatch.Status = status;

                updatedCount++;

                // If match just transitioned to finished, queue for scoring
                if (!wasFinishedBefore && existingMatch.Status == "FINISHED" && !string.IsNullOrEmpty(existingMatch.Result))
                {
                    // Save changes first before scoring, but we'll collect the IDs to score after SaveChangesAsync
                    // We need the database to reflect the FINISHED status and result for ScoringService to work
                    matchesToScore.Add(existingMatch.Id);
                }
            }
        }

        if (addedCount > 0 || updatedCount > 0)
        {
            await _dbContext.SaveChangesAsync();
            _logger.LogInformation("Matches sync completed. Added: {Added}, Updated: {Updated}", addedCount, updatedCount);

            // Execute scoring for newly finished matches
            foreach (var matchId in matchesToScore)
            {
                try
                {
                    await _scoringService.ScoreMatchVotesAsync(matchId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to score match {MatchId} during sync", matchId);
                }
            }
        }
        else
        {
            _logger.LogInformation("No match changes detected.");
        }
    }
}
