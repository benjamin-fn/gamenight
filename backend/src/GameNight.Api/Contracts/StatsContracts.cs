namespace GameNight.Api.Contracts;

// These are classes with setters instead of records because Dapper fills them in by column name.

public class LeaderboardRow
{
    public int Rank { get; init; }
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = "";
    public int Rating { get; init; }
    public int Matches { get; init; }
    public int Wins { get; init; }
    public int Draws { get; init; }
    public int Losses { get; init; }
    public int CurrentStreak { get; init; }
    public int LongestStreak { get; init; }
}

public class HeadToHeadRow
{
    public Guid GameId { get; init; }
    public string GameName { get; init; } = "";
    public int Matches { get; init; }
    public int WinsA { get; init; }
    public int WinsB { get; init; }
    public int Draws { get; init; }
}

public class MonthlyWinsRow
{
    public int Rank { get; init; }
    public Guid UserId { get; init; }
    public string DisplayName { get; init; } = "";
    public int Wins { get; init; }
    public int Matches { get; init; }
}

public class RatingPoint
{
    public Guid GameId { get; init; }
    public string GameName { get; init; } = "";
    public long MatchId { get; init; }
    public DateTime PlayedAt { get; init; }
    public int Rating { get; init; }
    public int Change { get; init; }
}
