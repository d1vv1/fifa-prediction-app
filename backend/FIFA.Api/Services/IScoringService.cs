namespace FIFA.Api.Services;

public interface IScoringService
{
    Task ScoreMatchVotesAsync(int matchId);
    Task ScoreCategoryVotesAsync(int categoryId);
}
