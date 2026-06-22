namespace FIFA.Api.Models;

public class Match
{
    public int Id { get; set; }
    public int ExternalId { get; set; }
    public int HomeTeamId { get; set; }
    public int AwayTeamId { get; set; }
    public string Stage { get; set; } = string.Empty;
    public string? Group { get; set; }
    public DateTimeOffset KickoffUtc { get; set; }
    public string TimeZoneId { get; set; } = "UTC";
    public int? HomeScore { get; set; }
    public int? AwayScore { get; set; }
    public string? Result { get; set; }
    public string Status { get; set; } = "SCHEDULED";
    public int PointsValue { get; set; } = 3;

    // Computed property
    public bool IsLocked => KickoffUtc <= DateTimeOffset.UtcNow;

    // Navigation
    public Team HomeTeam { get; set; } = null!;
    public Team AwayTeam { get; set; } = null!;
    public ICollection<MatchVote> MatchVotes { get; set; } = new List<MatchVote>();
}
