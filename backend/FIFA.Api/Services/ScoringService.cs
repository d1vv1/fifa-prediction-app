using FIFA.Api.Data;
using FIFA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FIFA.Api.Services;

public class ScoringService : IScoringService
{
    private readonly FifaDbContext _dbContext;
    private readonly ILogger<ScoringService> _logger;

    public ScoringService(FifaDbContext dbContext, ILogger<ScoringService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task ScoreMatchVotesAsync(int matchId)
    {
        var match = await _dbContext.Matches
            .Include(m => m.MatchVotes)
            .FirstOrDefaultAsync(m => m.Id == matchId);

        if (match == null)
        {
            _logger.LogWarning("Match with Id {MatchId} not found for scoring.", matchId);
            return;
        }

        if (match.Status != "FINISHED" || string.IsNullOrEmpty(match.Result))
        {
            _logger.LogWarning("Match {MatchId} is not finished or has no result yet. Status: {Status}, Result: {Result}", matchId, match.Status, match.Result);
            return;
        }

        _logger.LogInformation("Scoring match {MatchId} ({Home} vs {Away}), Result: {Result}", matchId, match.HomeTeamId, match.AwayTeamId, match.Result);

        foreach (var vote in match.MatchVotes)
        {
            // PredictedResult is Home, Away, Draw
            // Match.Result is Home, Away, Draw
            bool isCorrect = string.Equals(vote.PredictedResult, match.Result, StringComparison.OrdinalIgnoreCase);
            vote.IsCorrect = isCorrect;
            vote.PointsAwarded = isCorrect ? match.PointsValue : 0;
        }

        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Finished scoring {Count} votes for match {MatchId}", match.MatchVotes.Count, matchId);
    }

    public async Task ScoreCategoryVotesAsync(int categoryId)
    {
        var category = await _dbContext.Categories
            .Include(c => c.CategoryVotes)
            .FirstOrDefaultAsync(c => c.Id == categoryId);

        if (category == null)
        {
            _logger.LogWarning("Category with Id {CategoryId} not found for scoring.", categoryId);
            return;
        }

        if (string.IsNullOrEmpty(category.CorrectAnswer))
        {
            _logger.LogWarning("Category {CategoryId} ({Name}) does not have a correct answer yet.", categoryId, category.Name);
            return;
        }

        _logger.LogInformation("Scoring category {CategoryId} ({Name}), Correct Answer: {CorrectAnswer}", categoryId, category.Name, category.CorrectAnswer);

        foreach (var vote in category.CategoryVotes)
        {
            bool isCorrect = string.Equals(vote.PredictedAnswer.Trim(), category.CorrectAnswer.Trim(), StringComparison.OrdinalIgnoreCase);
            vote.IsCorrect = isCorrect;
            vote.PointsAwarded = isCorrect ? category.PointsValue : 0;
        }

        category.ResolvedAt = DateTimeOffset.UtcNow;

        await _dbContext.SaveChangesAsync();
        _logger.LogInformation("Finished scoring {Count} votes for category {CategoryId}", category.CategoryVotes.Count, categoryId);
    }
}
