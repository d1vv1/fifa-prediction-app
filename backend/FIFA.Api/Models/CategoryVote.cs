namespace FIFA.Api.Models;

public class CategoryVote
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int CategoryId { get; set; }
    public string PredictedAnswer { get; set; } = string.Empty;
    public bool? IsCorrect { get; set; }
    public int PointsAwarded { get; set; }
    public DateTimeOffset VotedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    public Employee Employee { get; set; } = null!;
    public Category Category { get; set; } = null!;
}
