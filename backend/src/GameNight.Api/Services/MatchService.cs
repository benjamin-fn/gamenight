using GameNight.Api.Contracts;
using GameNight.Api.Data;
using GameNight.Api.Domain;
using GameNight.Api.Hubs;
using GameNight.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GameNight.Api.Services;

public class MatchService(
    GameNightDbContext db, GroupAccess access, GroupNotifier notifier, ILogger<MatchService> logger)
{
    public async Task<MatchResponse> LogAsync(
        Guid groupId, LogMatchRequest request, Guid loggedById, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, loggedById, ct);
        var game = await access.GetGameAsync(groupId, request.GameId, ct);

        // The match and the new ratings must be saved together. If one failed on its own, the leaderboard
        // would no longer match the history, and nothing would ever correct it.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await LockGameAsync(game.Id, ct);
        var match = await RecordAsync(game, request.Participants, loggedById, ct);
        await transaction.CommitAsync(ct);

        var response = await GetAsync(match.Id, CancellationToken.None);
        await AnnounceAsync(groupId, response);
        return response;
    }

    /// <summary>
    /// Makes matches in the same game wait for each other until the transaction ends. Elo reads a rating
    /// and then writes a new one, so two matches logged at the same moment would otherwise both start
    /// from the old rating and one result would be lost. Different games do not block each other.
    /// </summary>
    public Task LockGameAsync(Guid gameId, CancellationToken ct) =>
        db.Database.ExecuteSqlAsync($"SELECT 1 FROM games WHERE id = {gameId} FOR UPDATE", ct);

    /// <summary>
    /// Saves a match and updates the ratings. The caller owns the transaction and must hold the game lock,
    /// which lets a tournament update its bracket in the same transaction.
    /// </summary>
    public async Task<Match> RecordAsync(
        Game game, IReadOnlyList<ParticipantRequest> participants, Guid loggedById, CancellationToken ct)
    {
        await ValidateAsync(game, participants, ct);

        var userIds = participants.Select(p => p.UserId).ToList();
        var ratings = await db.PlayerRatings
            .Where(r => r.GameId == game.Id && userIds.Contains(r.UserId))
            .ToDictionaryAsync(r => r.UserId, ct);

        // A player gets a rating row with their first match, so the leaderboard only lists people who play.
        foreach (var userId in userIds.Where(id => !ratings.ContainsKey(id)))
        {
            ratings[userId] = new PlayerRating { GameId = game.Id, UserId = userId };
            db.PlayerRatings.Add(ratings[userId]);
        }

        var newRatings = EloCalculator.Calculate(
            participants.Select(p => new EloEntry(p.UserId, ratings[p.UserId].Rating, p.Placement)).ToList());

        var match = new Match
        {
            GroupId = game.GroupId,
            GameId = game.Id,
            LoggedById = loggedById,
            // Set by the server while holding the lock, so the time order is the order the ratings were
            // calculated in. A time chosen by the client could end up in the middle of the history.
            PlayedAt = DateTime.UtcNow,
            Participants = participants.Select(p => new MatchParticipant
            {
                UserId = p.UserId,
                // Ties can be entered as 1, 1, 2 or 1, 1, 3. Count the players ahead to always store the latter.
                Placement = 1 + participants.Count(other => other.Placement < p.Placement),
                Score = p.Score,
                RatingBefore = ratings[p.UserId].Rating,
                RatingAfter = newRatings[p.UserId],
            }).ToList(),
        };
        db.Matches.Add(match);

        foreach (var rating in ratings.Values)
        {
            rating.Rating = newRatings[rating.UserId];
            rating.MatchesPlayed++;
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation(
            "Match {MatchId} logged in game {GameId} with {PlayerCount} players", match.Id, game.Id, participants.Count);
        return match;
    }

    /// <summary>Tells everyone in the group about a new match. Call only after the commit.</summary>
    public Task AnnounceAsync(Guid groupId, MatchResponse match) =>
        notifier.MatchLoggedAsync(new MatchLoggedEvent(groupId, match.GameId, match.Id, Summarize(match)));

    public async Task<MatchResponse> GetAsync(long matchId, CancellationToken ct) =>
        (await ToResponsesAsync(db.Matches.Where(m => m.Id == matchId), ct)).Single();

    public async Task<List<MatchResponse>> ListAsync(
        Guid groupId, Guid? gameId, int take, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);
        return await ToResponsesAsync(
            db.Matches
                .Where(m => m.GroupId == groupId && (gameId == null || m.GameId == gameId))
                .OrderByDescending(m => m.PlayedAt).ThenByDescending(m => m.Id)
                .Take(Math.Clamp(take, 1, 100)),
            ct);
    }

    private static Task<List<MatchResponse>> ToResponsesAsync(IQueryable<Match> matches, CancellationToken ct) =>
        matches.Select(m => new MatchResponse(
            m.Id,
            m.GameId,
            m.Game.Name,
            m.PlayedAt,
            m.Participants.OrderBy(p => p.Placement).ThenBy(p => p.User.DisplayName)
                .Select(p => new ParticipantResponse(
                    p.UserId, p.User.DisplayName, p.Placement, p.Score,
                    (int)Math.Round(p.RatingBefore), (int)Math.Round(p.RatingAfter)))
                .ToList()))
            .ToListAsync(ct);

    private async Task ValidateAsync(Game game, IReadOnlyList<ParticipantRequest> participants, CancellationToken ct)
    {
        if (participants.Select(p => p.UserId).Distinct().Count() != participants.Count)
            throw AppException.BadRequest("A player can only be listed once.");

        if (game.Type == GameType.OneVsOne)
        {
            if (participants.Count != 2)
                throw AppException.BadRequest("A 1v1 match needs exactly two players.");

            // Matches cannot be edited afterwards, so catch the easy mistake of picking the wrong winner.
            // Equal scores with a winner are fine, for example a football match decided on penalties.
            var (a, b) = (participants[0], participants[1]);
            if (a.Score is { } scoreA && b.Score is { } scoreB && scoreA != scoreB
                && Math.Sign(scoreB - scoreA) != Math.Sign(a.Placement - b.Placement))
                throw AppException.BadRequest("The winner does not match the score.");
        }

        var userIds = participants.Select(p => p.UserId).ToList();
        var members = await db.GroupMembers.CountAsync(
            m => m.GroupId == game.GroupId && userIds.Contains(m.UserId), ct);
        if (members != participants.Count)
            throw AppException.BadRequest("All players must be members of the group.");
    }

    private static string Summarize(MatchResponse match)
    {
        var first = match.Participants.Where(p => p.Placement == 1).Select(p => p.DisplayName).ToList();
        return first.Count == 1
            ? $"{first[0]} won {match.GameName}"
            : $"{string.Join(" and ", first)} drew in {match.GameName}";
    }
}
