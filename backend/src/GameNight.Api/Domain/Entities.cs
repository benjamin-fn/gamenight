namespace GameNight.Api.Domain;

public class User
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Always stored in lower case, so the unique index also catches "Alex@..." versus "alex@...".</summary>
    public required string Email { get; set; }
    public required string DisplayName { get; set; }
    public string PasswordHash { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Group
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Name { get; set; }
    public required string InviteCode { get; set; }
    public Guid CreatedById { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<GroupMember> Members { get; set; } = [];
    public List<Game> Games { get; set; } = [];
}

public class GroupMember
{
    public Guid GroupId { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

public enum GameType
{
    /// <summary>Exactly two players. Draws are allowed.</summary>
    OneVsOne,

    /// <summary>Two or more players ranked by placement.</summary>
    Multiplayer,
}

public class Game
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GroupId { get; set; }
    public required string Name { get; set; }
    public GameType Type { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Match
{
    /// <summary>
    /// A sequence number instead of a GUID: streaks and rating history need a stable order even when two
    /// matches share the same timestamp, and the insert order is exactly that.
    /// </summary>
    public long Id { get; set; }
    public Guid GroupId { get; set; }
    public Guid GameId { get; set; }
    public Game Game { get; set; } = null!;
    public Guid LoggedById { get; set; }
    public DateTime PlayedAt { get; set; }
    public List<MatchParticipant> Participants { get; set; } = [];
}

public class MatchParticipant
{
    public long MatchId { get; set; }
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    /// <summary>1 is best. Players who tie share a placement.</summary>
    public int Placement { get; set; }
    public int? Score { get; set; }

    // Both ratings are stored on the match, so the Elo chart is a plain read instead of a recalculation.
    public double RatingBefore { get; set; }
    public double RatingAfter { get; set; }
}

/// <summary>The current rating for one player in one game.</summary>
public class PlayerRating
{
    public Guid GameId { get; set; }
    public Guid UserId { get; set; }
    public double Rating { get; set; } = EloCalculator.StartRating;
    public int MatchesPlayed { get; set; }
}

public enum TournamentStatus
{
    InProgress,
    Completed,
}

public class Tournament
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid GroupId { get; set; }
    public Guid GameId { get; set; }
    public Game Game { get; set; } = null!;
    public required string Name { get; set; }
    public TournamentStatus Status { get; set; }
    public Guid? WinnerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<TournamentMatch> Matches { get; set; } = [];
}

/// <summary>One box in the bracket. Players are null until the previous round decides who they are.</summary>
public class TournamentMatch
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid TournamentId { get; set; }

    /// <summary>1 is the first round, the highest number is the final.</summary>
    public int Round { get; set; }

    /// <summary>Zero-based position from the top of the round.</summary>
    public int Slot { get; set; }
    public Guid? PlayerAId { get; set; }
    public Guid? PlayerBId { get; set; }
    public int? ScoreA { get; set; }
    public int? ScoreB { get; set; }
    public Guid? WinnerId { get; set; }

    /// <summary>The logged match behind the result. Stays null for a bye, because nothing was played.</summary>
    public long? MatchId { get; set; }
}
