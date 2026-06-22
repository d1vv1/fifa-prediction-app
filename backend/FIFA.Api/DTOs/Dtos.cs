namespace FIFA.Api.DTOs;

// === Auth DTOs ===
public record DevLoginRequest(string Email, string DisplayName);
public record DevLoginResponse(string Token, DateTimeOffset ExpiresAt);

// === Team DTOs ===
public record TeamDto(int Id, int ExternalId, string Name, string Code, string? FlagUrl, string? Group);

// === Match DTOs ===
public record MatchDto(
    int Id,
    int ExternalId,
    TeamDto HomeTeam,
    TeamDto AwayTeam,
    string Stage,
    string? Group,
    DateTimeOffset KickoffUtc,
    int? HomeScore,
    int? AwayScore,
    string? Result,
    string Status,
    int PointsValue,
    bool IsLocked,
    MatchVoteDto? UserVote
);

public record MatchVoteDto(
    int Id,
    string PredictedResult,
    bool? IsCorrect,
    int PointsAwarded,
    DateTimeOffset VotedAt
);

public record PlaceMatchVoteRequest(string PredictedResult);

// === Category DTOs ===
public record CategoryDto(
    int Id,
    string Name,
    string? Description,
    string AnswerType,
    int PointsValue,
    DateTimeOffset LockAtUtc,
    string? CorrectAnswer,
    DateTimeOffset? ResolvedAt,
    bool IsLocked,
    CategoryVoteDto? UserVote
);

public record CategoryVoteDto(
    int Id,
    string PredictedAnswer,
    bool? IsCorrect,
    int PointsAwarded,
    DateTimeOffset VotedAt
);

public record PlaceCategoryVoteRequest(string PredictedAnswer);

// === Category Admin DTOs ===
public record ResolveCategoryRequest(string CorrectAnswer);

// === Leaderboard DTOs ===
public record LeaderboardEntryDto(
    int Rank,
    int EmployeeId,
    string DisplayName,
    string Email,
    string? AvatarUrl,
    int TotalPoints,
    int CorrectPredictions,
    DateTimeOffset? EarliestCorrectVote
);

public record LeaderboardResponse(
    IReadOnlyList<LeaderboardEntryDto> Entries,
    int TotalCount,
    int Page,
    int PageSize
);

// === User Profile DTOs ===
public record UserProfileDto(
    int Id,
    string DisplayName,
    string Email,
    string? AvatarUrl,
    bool IsAdmin,
    int TotalMatchPoints,
    int TotalCategoryPoints,
    int TotalPoints,
    int CorrectMatchPredictions,
    int CorrectCategoryPredictions,
    int TotalVotes
);

// === External API DTOs (football-data.org) ===
public record ExternalTeam(int Id, string Name, string Tla, string? Crest, string? Group);

public record ExternalMatch(
    int Id,
    string Stage,
    string? Group,
    DateTimeOffset UtcDate,
    string Status,
    ExternalMatchScore? Score,
    ExternalMatchTeam HomeTeam,
    ExternalMatchTeam AwayTeam
);

public record ExternalMatchScore(
    ExternalMatchScoreDetail? FullTime,
    string? Winner
);

public record ExternalMatchScoreDetail(int? Home, int? Away);

public record ExternalMatchTeam(int? Id, string? Name);
