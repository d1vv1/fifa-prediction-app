using FIFA.Api.DTOs;

namespace FIFA.Api.Services;

public interface IFootballDataProvider
{
    Task<IEnumerable<ExternalTeam>> GetTeamsAsync();
    Task<IEnumerable<ExternalMatch>> GetMatchesAsync();
}
