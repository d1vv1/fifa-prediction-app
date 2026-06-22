namespace FIFA.Api.Models;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string AnswerType { get; set; } = "Team"; // Team or Player
    public int PointsValue { get; set; } = 5;
    public DateTimeOffset LockAtUtc { get; set; }
    public string? CorrectAnswer { get; set; }
    public DateTimeOffset? ResolvedAt { get; set; }

    // Computed property
    public bool IsLocked => LockAtUtc <= DateTimeOffset.UtcNow;

    // Navigation
    public ICollection<CategoryVote> CategoryVotes { get; set; } = new List<CategoryVote>();
}
