using GameNight.Api.Domain;
using GameNight.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameNight.Api.Data.Seed;

/// <summary>
/// Fills an empty database with a group of friends and about five months of matches, so there is
/// something to look at on the first start. Controlled by Demo:Seed.
/// </summary>
/// <remarks>
/// All dates are relative to today, which keeps "king of the month" and the charts current no matter when
/// the project is started. The random numbers have a fixed seed, so the data looks the same every time.
/// </remarks>
public class DemoSeeder(GameNightDbContext db, IPasswordHasher<User> hasher, ILogger<DemoSeeder> logger)
{
    public const string LoginEmail = "alex@example.com";

    private const int Weeks = 22;
    private static readonly string[] Names = ["Alex", "Maja", "Oskar", "Lina", "Erik", "Sara", "Viktor"];

    // Hidden strength per player and game, on the same scale as Elo. The results are random but follow
    // these, so every player gets a best game and the rating curves have something to find.
    private static readonly (string Name, GameType Type, int[] Strength)[] GameSetups =
    [
        ("FIFA", GameType.OneVsOne, [1180, 930, 1260, 880, 1050, 1000, 800]),
        ("Darts", GameType.OneVsOne, [960, 1200, 900, 1080, 1010, 850, 1150]),
        ("Poker", GameType.Multiplayer, [1090, 1130, 940, 1010, 860, 1180, 950]),
        ("Catan", GameType.Multiplayer, [900, 1020, 980, 1220, 1120, 1040, 870]),
    ];

    private readonly Random _random = new(2024);
    private readonly Dictionary<(Guid GameId, Guid UserId), PlayerRating> _ratings = [];
    private readonly Dictionary<(Guid GameId, Guid UserId), int> _strength = [];

    public async Task SeedAsync(string password, CancellationToken ct = default)
    {
        // The API restarts far more often than it meets an empty database.
        if (await db.Users.AnyAsync(u => u.Email == LoginEmail, ct))
            return;

        var start = DateTime.UtcNow.AddDays(-7 * Weeks);
        var users = Names.Select(name => new User
        {
            Email = $"{name.ToLowerInvariant()}@example.com",
            DisplayName = name,
            CreatedAt = start,
        }).ToList();
        foreach (var user in users)
            user.PasswordHash = hasher.HashPassword(user, password);

        var group = new Group
        {
            Name = "Friday crew",
            InviteCode = GroupService.CreateInviteCode(),
            CreatedById = users[0].Id,
            CreatedAt = start,
            Members = users.Select(u => new GroupMember { UserId = u.Id, User = u, JoinedAt = start }).ToList(),
            Games = GameSetups.Select(g => new Game { Name = g.Name, Type = g.Type, CreatedAt = start }).ToList(),
        };
        foreach (var (game, setup) in group.Games.Zip(GameSetups))
            foreach (var (user, strength) in users.Zip(setup.Strength))
                _strength[(game.Id, user.Id)] = strength;

        db.Users.AddRange(users);
        db.Groups.Add(group);

        var fifa = group.Games[0];
        var darts = group.Games[1];

        // Oldest first, since every Elo change builds on the one before. The last evening started a few
        // hours ago, so it is always in the past and almost always in the current month.
        for (var week = Weeks; week >= 0; week--)
        {
            var evening = DateTime.UtcNow.AddDays(-7 * week).AddHours(-5);
            PlayEvening(group, users, evening, matches: _random.Next(5, 9));

            if (week == 8)
                PlayTournament(group, fifa, users, "Autumn Cup", evening.AddHours(3.5), matchesToPlay: int.MaxValue);
            if (week == 0)
                PlayTournament(group, darts, users, "Friday Darts Cup", evening.AddHours(3.5), matchesToPlay: 4);
        }

        db.PlayerRatings.AddRange(_ratings.Values);

        // One SaveChanges is one transaction: the demo is either complete or not there at all.
        await db.SaveChangesAsync(ct);
        logger.LogInformation("Seeded demo group {GroupName} with {UserCount} players", group.Name, users.Count);
    }

    private void PlayEvening(Group group, List<User> users, DateTime evening, int matches)
    {
        // Not everyone can make it every week.
        var present = users.OrderBy(_ => _random.Next()).Take(_random.Next(4, users.Count + 1)).ToList();

        for (var i = 0; i < matches; i++)
        {
            var game = group.Games[_random.Next(group.Games.Count)];
            var count = game.Type == GameType.OneVsOne ? 2 : _random.Next(3, Math.Min(present.Count, 5) + 1);
            var players = present.OrderBy(_ => _random.Next()).Take(count).ToList();
            AddMatch(group, game, players, evening.AddMinutes(25 * i), allowDraw: game.Name == "FIFA");
        }
    }

    private void PlayTournament(
        Group group, Game game, List<User> users, string name, DateTime startsAt, int matchesToPlay)
    {
        var byId = users.ToDictionary(u => u.Id);
        var seeded = users.OrderByDescending(u => RatingOf(game, u).Rating).Select(u => u.Id).ToList();
        var tournament = new Tournament
        {
            GroupId = group.Id,
            Game = game,
            Name = name,
            CreatedAt = startsAt,
            Matches = BracketBuilder.Build(seeded),
        };
        db.Tournaments.Add(tournament);

        var played = 0;
        foreach (var slot in tournament.Matches.Where(m => m.WinnerId is null).OrderBy(m => m.Round).ToList())
        {
            if (played == matchesToPlay)
                return;

            var players = new List<User> { byId[slot.PlayerAId!.Value], byId[slot.PlayerBId!.Value] };
            var match = AddMatch(group, game, players, startsAt.AddMinutes(10 * ++played), allowDraw: false);

            // Match ids come from the database, so the link has to be set up as a tracked relation.
            db.Entry(slot).Property(m => m.MatchId).CurrentValue = db.Entry(match).Property(m => m.Id).CurrentValue;
            slot.ScoreA = match.Participants.Single(p => p.UserId == slot.PlayerAId).Score;
            slot.ScoreB = match.Participants.Single(p => p.UserId == slot.PlayerBId).Score;
            slot.WinnerId = match.Participants.Single(p => p.Placement == 1).UserId;
            if (!BracketBuilder.Advance(tournament.Matches, slot))
            {
                tournament.Status = TournamentStatus.Completed;
                tournament.WinnerId = slot.WinnerId;
            }
        }
    }

    private Match AddMatch(Group group, Game game, List<User> players, DateTime playedAt, bool allowDraw)
    {
        // Today's form: the hidden strength plus luck. The spread is wide enough for regular upsets.
        var ranking = players
            .OrderByDescending(p => _strength[(game.Id, p.Id)] + (_random.NextDouble() - 0.5) * 700)
            .ToList();
        var isDraw = allowDraw && _random.NextDouble() < 0.12;

        var entries = ranking
            .Select((p, i) => new EloEntry(p.Id, RatingOf(game, p).Rating, isDraw ? 1 : i + 1)).ToList();
        var newRatings = EloCalculator.Calculate(entries);
        var scores = CreateScores(game, ranking.Count, isDraw);

        var match = new Match
        {
            GroupId = group.Id,
            Game = game,
            LoggedById = ranking[0].Id,
            PlayedAt = playedAt,
            Participants = entries.Select((entry, i) => new MatchParticipant
            {
                UserId = entry.UserId,
                Placement = entry.Placement,
                Score = scores[i],
                RatingBefore = entry.Rating,
                RatingAfter = newRatings[entry.UserId],
            }).ToList(),
        };
        db.Matches.Add(match);

        foreach (var player in ranking)
        {
            var rating = RatingOf(game, player);
            rating.Rating = newRatings[player.Id];
            rating.MatchesPlayed++;
        }
        return match;
    }

    /// <summary>Scores that look right for each game, best player first.</summary>
    private int?[] CreateScores(Game game, int players, bool isDraw)
    {
        switch (game.Name)
        {
            case "FIFA":
                var loser = _random.Next(0, 4);
                return [isDraw ? loser : loser + _random.Next(1, 4), loser];
            case "Darts":
                return [3, _random.Next(0, 3)];
            case "Catan":
                // Catan ends at ten points.
                return [10, .. Enumerable.Range(0, players - 1).Select(_ => (int?)_random.Next(4, 10)).OrderDescending()];
            default:
                return new int?[players];
        }
    }

    private PlayerRating RatingOf(Game game, User user)
    {
        if (!_ratings.TryGetValue((game.Id, user.Id), out var rating))
            _ratings[(game.Id, user.Id)] = rating = new PlayerRating { GameId = game.Id, UserId = user.Id };
        return rating;
    }
}
