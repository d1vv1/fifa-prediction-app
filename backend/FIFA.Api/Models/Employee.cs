namespace FIFA.Api.Models;

public class Employee
{
    public int Id { get; set; }
    public string EntraObjectId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public bool IsAdmin { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Navigation
    public ICollection<MatchVote> MatchVotes { get; set; } = new List<MatchVote>();
    public ICollection<CategoryVote> CategoryVotes { get; set; } = new List<CategoryVote>();
}
