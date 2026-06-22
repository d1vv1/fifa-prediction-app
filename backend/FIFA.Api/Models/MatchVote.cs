namespace FIFA.Api.Models;

public class MatchVote
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int MatchId { get; set; }
    public string PredictedResult { get; set; } = string.Empty; // Home, Away, Draw
    public bool? IsCorrect { get; set; }
    public int PointsAwarded { get; set; }
    public DateTimeOffset VotedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    public Employee Employee { get; set; } = null!;
    public Match Match { get; set; } = null!;
}
