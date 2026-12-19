using GameNight.Api.Contracts;
using GameNight.Api.Data;
using GameNight.Api.Domain;
using GameNight.Api.Hubs;
using GameNight.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GameNight.Api.Services;

public class TournamentService(
    GameNightDbContext db, GroupAccess access, MatchService matches, GroupNotifier notifier,
    ILogger<TournamentService> logger)
{
    public async Task<List<TournamentSummary>> ListAsync(Guid groupId, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);
        return await db.Tournaments
            .Where(t => t.GroupId == groupId)
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TournamentSummary(
                t.Id, t.Name, t.Game.Name, t.Status,
                db.Users.Where(u => u.Id == t.WinnerId).Select(u => u.DisplayName).FirstOrDefault(),
                t.CreatedAt))
            .ToListAsync(ct);
    }

    public async Task<TournamentResponse> GetAsync(Guid groupId, Guid tournamentId, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);
        return await ToResponseAsync(await FindAsync(groupId, tournamentId, ct), ct);
    }

    public async Task<TournamentResponse> CreateAsync(
        Guid groupId, CreateTournamentRequest request, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);
        var game = await access.GetGameAsync(groupId, request.GameId, ct);

        // A knockout match has to send exactly one player on, which a multiplayer placement does not do.
        if (game.Type != GameType.OneVsOne)
            throw AppException.BadRequest("Tournaments can only be played in 1v1 games.");
        if (request.PlayerIds.Distinct().Count() != request.PlayerIds.Count)
            throw AppException.BadRequest("A player can only enter once.");

        var members = await db.GroupMembers
            .Where(m => m.GroupId == groupId && request.PlayerIds.Contains(m.UserId))
            .Select(m => new
            {
                m.UserId,
                m.User.DisplayName,
                Rating = db.PlayerRatings
                    .Where(r => r.GameId == game.Id && r.UserId == m.UserId)
                    .Select(r => (double?)r.Rating).FirstOrDefault(),
            })
            .ToListAsync(ct);
        if (members.Count != request.PlayerIds.Count)
            throw AppException.BadRequest("All players must be members of the group.");

        // Seeding by Elo keeps the two favourites apart until the final.
        var seeded = members
            .OrderByDescending(m => m.Rating ?? EloCalculator.StartRating)
            .ThenBy(m => m.DisplayName)
            .Select(m => m.UserId).ToList();

        var tournament = new Tournament
        {
            GroupId = groupId,
            GameId = game.Id,
            Game = game,
            Name = request.Name.Trim(),
            Matches = BracketBuilder.Build(seeded),
        };
        db.Tournaments.Add(tournament);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Tournament {TournamentId} created with {PlayerCount} players", tournament.Id, seeded.Count);
        await notifier.TournamentUpdatedAsync(new TournamentUpdatedEvent(groupId, tournament.Id));
        return await ToResponseAsync(tournament, CancellationToken.None);
    }

    public async Task<TournamentResponse> ReportResultAsync(
        Guid groupId, Guid tournamentId, Guid bracketMatchId, TournamentResultRequest request, Guid userId,
        CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);
        var gameId = await db.Tournaments
            .Where(t => t.Id == tournamentId && t.GroupId == groupId)
            .Select(t => (Guid?)t.GameId).SingleOrDefaultAsync(ct)
            ?? throw AppException.NotFound("Tournament not found.");

        // The match, the ratings and the bracket change together or not at all. The bracket is read after
        // taking the lock, so if two people report the same match, the second one sees the first result.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await matches.LockGameAsync(gameId, ct);

        var tournament = await FindAsync(groupId, tournamentId, ct);
        var bracketMatch = tournament.Matches.SingleOrDefault(m => m.Id == bracketMatchId)
            ?? throw AppException.NotFound("Match not found.");

        if (bracketMatch.WinnerId is not null)
            throw AppException.Conflict("This match already has a result.");
        if (bracketMatch.PlayerAId is not { } playerA || bracketMatch.PlayerBId is not { } playerB)
            throw AppException.Conflict("Both players must be decided before the match can be played.");
        if (request.WinnerId != playerA && request.WinnerId != playerB)
            throw AppException.BadRequest("The winner must be one of the two players.");

        // Tournament games go through the same path as any other match, so they count for Elo and streaks.
        var match = await matches.RecordAsync(
            tournament.Game,
            [
                new ParticipantRequest(playerA, request.WinnerId == playerA ? 1 : 2, request.ScoreA),
                new ParticipantRequest(playerB, request.WinnerId == playerB ? 1 : 2, request.ScoreB),
            ],
            userId, ct);

        bracketMatch.MatchId = match.Id;
        bracketMatch.ScoreA = request.ScoreA;
        bracketMatch.ScoreB = request.ScoreB;
        bracketMatch.WinnerId = request.WinnerId;

        if (!BracketBuilder.Advance(tournament.Matches, bracketMatch))
        {
            tournament.Status = TournamentStatus.Completed;
            tournament.WinnerId = request.WinnerId;
            logger.LogInformation("Tournament {TournamentId} won by {UserId}", tournament.Id, request.WinnerId);
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);

        await matches.AnnounceAsync(groupId, await matches.GetAsync(match.Id, CancellationToken.None));
        await notifier.TournamentUpdatedAsync(new TournamentUpdatedEvent(groupId, tournamentId));
        return await ToResponseAsync(tournament, CancellationToken.None);
    }

    private async Task<Tournament> FindAsync(Guid groupId, Guid tournamentId, CancellationToken ct) =>
        await db.Tournaments
            .Include(t => t.Game)
            .Include(t => t.Matches)
            .SingleOrDefaultAsync(t => t.Id == tournamentId && t.GroupId == groupId, ct)
        ?? throw AppException.NotFound("Tournament not found.");

    private async Task<TournamentResponse> ToResponseAsync(Tournament tournament, CancellationToken ct)
    {
        var playerIds = tournament.Matches
            .SelectMany(m => new[] { m.PlayerAId, m.PlayerBId }).OfType<Guid>().Distinct().ToList();
        var players = await db.Users
            .Where(u => playerIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => new UserResponse(u.Id, u.DisplayName), ct);

        UserResponse? Player(Guid? id) => id is { } userId ? players[userId] : null;

        return new TournamentResponse(
            tournament.Id,
            tournament.Name,
            tournament.GameId,
            tournament.Game.Name,
            tournament.Status,
            Player(tournament.WinnerId),
            tournament.Matches.OrderBy(m => m.Round).ThenBy(m => m.Slot)
                .Select(m => new BracketMatchResponse(
                    m.Id, m.Round, m.Slot, Player(m.PlayerAId), Player(m.PlayerBId), m.ScoreA, m.ScoreB, m.WinnerId,
                    IsBye: m.Round == 1 && m.PlayerBId is null))
                .ToList());
    }
}
