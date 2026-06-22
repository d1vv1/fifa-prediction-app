namespace FIFA.Api.Services;

public interface IMatchService
{
    Task SeedCategoriesAsync();
    Task SyncTeamsAsync();
    Task SyncMatchesAndScoreAsync();
}
