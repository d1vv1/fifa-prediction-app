using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FIFA.Api.DTOs;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace FIFA.Api.Services;

public class FootballDataOrgProvider : IFootballDataProvider
{
    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly ILogger<FootballDataOrgProvider> _logger;
    private readonly string _apiKey;
    private readonly string _baseUrl;

    private const string CacheKeyExtTeams = "ext_teams";
    private const string CacheKeyExtMatches = "ext_matches";

    public FootballDataOrgProvider(
        HttpClient httpClient,
        IMemoryCache cache,
        IConfiguration configuration,
        ILogger<FootballDataOrgProvider> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _logger = logger;
        _apiKey = configuration["FootballData:ApiKey"] ?? string.Empty;
        _baseUrl = configuration["FootballData:BaseUrl"] ?? "https://api.football-data.org/v4";
    }

    private bool IsDummyKey => string.IsNullOrWhiteSpace(_apiKey) || 
                               _apiKey.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase) ||
                               _apiKey == "placeholder";

    public async Task<IEnumerable<ExternalTeam>> GetTeamsAsync()
    {
        if (IsDummyKey)
        {
            _logger.LogWarning("FootballData:ApiKey is not configured or is a placeholder. Using mock teams for development.");
            return GetMockTeams();
        }

        // Return cached teams if present to prevent hitting rate limits
        if (_cache.TryGetValue(CacheKeyExtTeams, out IEnumerable<ExternalTeam>? cachedTeams) && cachedTeams != null)
        {
            _logger.LogInformation("Using cached external teams response.");
            return cachedTeams;
        }

        try
        {
            await CheckThrottlingAsync();

            var request = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/competitions/WC/teams?season=2026");
            request.Headers.Add("X-Auth-Token", _apiKey);

            var response = await _httpClient.SendAsync(request);
            
            // Log rate limit headers
            ProcessThrottlingHeaders(response.Headers);

            if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            {
                Handle429Response(response.Headers);
                return GetMockTeams();
            }

            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogError("Failed to fetch teams from football-data.org API. Status: {Status}, Content: {Content}", response.StatusCode, content);
                return GetMockTeams(); // Fallback to mock teams
            }

            var result = await response.Content.ReadFromJsonAsync<TeamsApiResponse>();
            var teams = result?.Teams ?? new List<ExternalTeam>();

            if (teams.Any())
            {
                // Cache the response for 5 minutes (teams do not change)
                _cache.Set(CacheKeyExtTeams, teams, TimeSpan.FromMinutes(5));
            }

            return teams;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while fetching teams from football-data.org");
            return GetMockTeams();
        }
    }

    public async Task<IEnumerable<ExternalMatch>> GetMatchesAsync()
    {
        if (IsDummyKey)
        {
            _logger.LogWarning("FootballData:ApiKey is not configured or is a placeholder. Using mock matches for development.");
            return GetMockMatches();
        }

        // Return cached matches if present to prevent hitting rate limits
        if (_cache.TryGetValue(CacheKeyExtMatches, out IEnumerable<ExternalMatch>? cachedMatches) && cachedMatches != null)
        {
            _logger.LogInformation("Using cached external matches response.");
            return cachedMatches;
        }

        try
        {
            await CheckThrottlingAsync();

            var request = new HttpRequestMessage(HttpMethod.Get, $"{_baseUrl}/competitions/WC/matches?season=2026");
            request.Headers.Add("X-Auth-Token", _apiKey);

            var response = await _httpClient.SendAsync(request);

            // Log rate limit headers
            ProcessThrottlingHeaders(response.Headers);

            if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
            {
                Handle429Response(response.Headers);
                return GetMockMatches();
            }

            if (!response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogError("Failed to fetch matches from football-data.org API. Status: {Status}, Content: {Content}", response.StatusCode, content);
                return GetMockMatches(); // Fallback to mock matches
            }

            var result = await response.Content.ReadFromJsonAsync<MatchesApiResponse>();
            var matches = result?.Matches ?? new List<ExternalMatch>();

            if (matches.Any())
            {
                // Cache the response for 1 minute (safe balance for rates/syncs)
                _cache.Set(CacheKeyExtMatches, matches, TimeSpan.FromMinutes(1));
            }

            return matches;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception occurred while fetching matches from football-data.org");
            return GetMockMatches();
        }
    }

    private async Task CheckThrottlingAsync()
    {
        if (_cache.TryGetValue("football_data_rate_limit_reset_time", out DateTimeOffset resetTime))
        {
            var delay = resetTime - DateTimeOffset.UtcNow;
            if (delay > TimeSpan.Zero)
            {
                if (delay.TotalSeconds <= 15)
                {
                    _logger.LogWarning("football-data.org rate limit active. Throttling request: waiting {DelaySeconds:F1} seconds for reset...", delay.TotalSeconds);
                    await Task.Delay(delay);
                }
                else
                {
                    _logger.LogWarning("football-data.org rate limit active. Throttle wait is too long ({DelaySeconds:F1}s). Request will bypass API call.", delay.TotalSeconds);
                    throw new HttpRequestException("Rate limit throttle active", null, System.Net.HttpStatusCode.TooManyRequests);
                }
            }
        }
    }

    private void Handle429Response(HttpResponseHeaders headers)
    {
        var retryAfterSeconds = 60; // Default fallback
        if (headers.RetryAfter?.Delta.HasValue == true)
        {
            retryAfterSeconds = (int)headers.RetryAfter.Delta.Value.TotalSeconds;
        }
        else if (headers.TryGetValues("X-RequestCounter-Reset", out var resetValues) &&
                 int.TryParse(resetValues.FirstOrDefault(), out int resetSecs))
        {
            retryAfterSeconds = resetSecs;
        }

        var resetTime = DateTimeOffset.UtcNow.AddSeconds(retryAfterSeconds);
        _cache.Set("football_data_rate_limit_reset_time", resetTime, resetTime);
        _logger.LogError("football-data.org rate limit EXHAUSTED (429). Retry-after: {RetryAfter} seconds. Throttling active until {ResetTime}", retryAfterSeconds, resetTime);
    }

    private void ProcessThrottlingHeaders(HttpResponseHeaders headers)
    {
        int available = -1;
        int reset = -1;

        if (headers.TryGetValues("X-Requests-Available-Minute", out var availableValues) &&
            int.TryParse(availableValues.FirstOrDefault(), out int av))
        {
            available = av;
            _logger.LogInformation("football-data.org API requests available this minute: {Available}", available);
        }

        if (headers.TryGetValues("X-RequestCounter-Reset", out var resetValues) &&
            int.TryParse(resetValues.FirstOrDefault(), out int rs))
        {
            reset = rs;
            _logger.LogInformation("football-data.org API request limit resets in: {Reset} seconds", reset);
        }

        if (available == 0 && reset > 0)
        {
            var resetTime = DateTimeOffset.UtcNow.AddSeconds(reset);
            _cache.Set("football_data_rate_limit_reset_time", resetTime, resetTime);
            _logger.LogWarning("football-data.org API rate limit reached (0 remaining). Throttling next requests until reset at {ResetTime} ({Reset}s)", resetTime, reset);
        }
        else if (available == 1)
        {
            _logger.LogWarning("football-data.org API rate limit nearly reached! Only 1 request left this minute.");
        }
    }

    private class TeamsApiResponse
    {
        [JsonPropertyName("teams")]
        public List<ExternalTeam> Teams { get; set; } = new();
    }

    private class MatchesApiResponse
    {
        [JsonPropertyName("matches")]
        public List<ExternalMatch> Matches { get; set; } = new();
    }

    // Mock data for seamless offline development
    private IEnumerable<ExternalTeam> GetMockTeams()
    {
        var teamsList = new List<(string Group, string Code, string Name, int Id)>
        {
            // Group A
            ("Group A", "MEX", "Mexico", 1),
            ("Group A", "RSA", "South Africa", 2),
            ("Group A", "KOR", "Korea Republic", 3),
            ("Group A", "CZE", "Czechia", 4),
            // Group B
            ("Group B", "CAN", "Canada", 5),
            ("Group B", "BIH", "Bosnia and Herzegovina", 6),
            ("Group B", "QAT", "Qatar", 7),
            ("Group B", "SUI", "Switzerland", 8),
            // Group C
            ("Group C", "BRA", "Brazil", 9),
            ("Group C", "MAR", "Morocco", 10),
            ("Group C", "HAI", "Haiti", 11),
            ("Group C", "SCO", "Scotland", 12),
            // Group D
            ("Group D", "USA", "United States", 13),
            ("Group D", "PAR", "Paraguay", 14),
            ("Group D", "AUS", "Australia", 15),
            ("Group D", "TUR", "Turkiye", 16),
            // Group E
            ("Group E", "GER", "Germany", 17),
            ("Group E", "CUW", "Curacao", 18),
            ("Group E", "CIV", "Cote d'Ivoire", 19),
            ("Group E", "ECU", "Ecuador", 20),
            // Group F
            ("Group F", "NED", "Netherlands", 21),
            ("Group F", "JPN", "Japan", 22),
            ("Group F", "SWE", "Sweden", 23),
            ("Group F", "TUN", "Tunisia", 24),
            // Group G
            ("Group G", "BEL", "Belgium", 25),
            ("Group G", "EGY", "Egypt", 26),
            ("Group G", "IRN", "IR Iran", 27),
            ("Group G", "NZL", "New Zealand", 28),
            // Group H
            ("Group H", "ESP", "Spain", 29),
            ("Group H", "CPV", "Cabo Verde", 30),
            ("Group H", "KSA", "Saudi Arabia", 31),
            ("Group H", "URU", "Uruguay", 32),
            // Group I
            ("Group I", "FRA", "France", 33),
            ("Group I", "SEN", "Senegal", 34),
            ("Group I", "IRQ", "Iraq", 35),
            ("Group I", "NOR", "Norway", 36),
            // Group J
            ("Group J", "ARG", "Argentina", 37),
            ("Group J", "ALG", "Algeria", 38),
            ("Group J", "AUT", "Austria", 39),
            ("Group J", "JOR", "Jordan", 40),
            // Group K
            ("Group K", "POR", "Portugal", 41),
            ("Group K", "COD", "Congo DR", 42),
            ("Group K", "UZB", "Uzbekistan", 43),
            ("Group K", "COL", "Colombia", 44),
            // Group L
            ("Group L", "ENG", "England", 45),
            ("Group L", "CRO", "Croatia", 46),
            ("Group L", "GHA", "Ghana", 47),
            ("Group L", "PAN", "Panama", 48)
        };

        return teamsList.Select(t => new ExternalTeam(
            t.Id,
            t.Name,
            t.Code,
            $"https://crests.football-data.org/{t.Code.ToLower()}.png",
            t.Group
        ));
    }

    private IEnumerable<ExternalMatch> GetMockMatches()
    {
        var matches = new List<ExternalMatch>();
        var now = DateTimeOffset.UtcNow;

        // Generate a few past matches (finished)
        matches.Add(new ExternalMatch(
            1001,
            "GROUP_STAGE",
            "Group A",
            now.AddDays(-2),
            "FINISHED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(2, 1), "HOME_TEAM"),
            new ExternalMatchTeam(1, "Mexico"),
            new ExternalMatchTeam(2, "South Africa")
        ));

        matches.Add(new ExternalMatch(
            1002,
            "GROUP_STAGE",
            "Group A",
            now.AddDays(-1),
            "FINISHED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(1, 1), "DRAW"),
            new ExternalMatchTeam(3, "Korea Republic"),
            new ExternalMatchTeam(4, "Czechia")
        ));

        // Generate matches happening soon (live / scheduled)
        matches.Add(new ExternalMatch(
            1003,
            "GROUP_STAGE",
            "Group B",
            now.AddHours(2), // 2 hours from now
            "TIMED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(null, null), null),
            new ExternalMatchTeam(5, "Canada"),
            new ExternalMatchTeam(7, "Qatar")
        ));

        matches.Add(new ExternalMatch(
            1004,
            "GROUP_STAGE",
            "Group B",
            now.AddHours(4),
            "TIMED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(null, null), null),
            new ExternalMatchTeam(8, "Switzerland"),
            new ExternalMatchTeam(6, "Bosnia and Herzegovina")
        ));

        matches.Add(new ExternalMatch(
            1005,
            "GROUP_STAGE",
            "Group C",
            now.AddDays(1),
            "TIMED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(null, null), null),
            new ExternalMatchTeam(9, "Brazil"),
            new ExternalMatchTeam(10, "Morocco")
        ));

        matches.Add(new ExternalMatch(
            1006,
            "GROUP_STAGE",
            "Group C",
            now.AddDays(2),
            "TIMED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(null, null), null),
            new ExternalMatchTeam(11, "Haiti"),
            new ExternalMatchTeam(12, "Scotland")
        ));

        matches.Add(new ExternalMatch(
            1007,
            "GROUP_STAGE",
            "Group D",
            now.AddDays(3),
            "TIMED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(null, null), null),
            new ExternalMatchTeam(13, "United States"),
            new ExternalMatchTeam(14, "Paraguay")
        ));

        matches.Add(new ExternalMatch(
            1008,
            "GROUP_STAGE",
            "Group D",
            now.AddDays(4),
            "TIMED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(null, null), null),
            new ExternalMatchTeam(15, "Australia"),
            new ExternalMatchTeam(16, "Turkiye")
        ));

        // Let's add Argentina vs Algeria as a high profile group stage match in Group J
        matches.Add(new ExternalMatch(
            1009,
            "GROUP_STAGE",
            "Group J",
            now.AddDays(5),
            "TIMED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(null, null), null),
            new ExternalMatchTeam(37, "Argentina"),
            new ExternalMatchTeam(38, "Algeria")
        ));

        // England vs Croatia in Group L
        matches.Add(new ExternalMatch(
            1010,
            "GROUP_STAGE",
            "Group L",
            now.AddDays(6),
            "TIMED",
            new ExternalMatchScore(new ExternalMatchScoreDetail(null, null), null),
            new ExternalMatchTeam(45, "England"),
            new ExternalMatchTeam(46, "Croatia")
        ));

        return matches;
    }
}
