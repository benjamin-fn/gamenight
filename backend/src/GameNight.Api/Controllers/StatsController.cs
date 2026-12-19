using GameNight.Api.Auth;
using GameNight.Api.Contracts;
using GameNight.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameNight.Api.Controllers;

/// <summary>Read-only statistics. Every endpoint runs one of the SQL files in /database/queries.</summary>
[ApiController]
[Route("api/groups/{groupId:guid}/stats")]
public class StatsController(StatsService stats) : ControllerBase
{
    /// <summary>Leaderboard for one game, or overall when gameId is left out. Includes win streaks.</summary>
    [HttpGet("leaderboard")]
    public Task<IReadOnlyList<LeaderboardRow>> Leaderboard(
        Guid groupId, CancellationToken ct, [FromQuery] Guid? gameId = null) =>
        stats.GetLeaderboardAsync(groupId, gameId, User.GetUserId(), ct);

    /// <summary>Results between two players, per game.</summary>
    [HttpGet("head-to-head")]
    public Task<IReadOnlyList<HeadToHeadRow>> HeadToHead(
        Guid groupId, [FromQuery] Guid playerA, [FromQuery] Guid playerB, CancellationToken ct) =>
        stats.GetHeadToHeadAsync(groupId, playerA, playerB, User.GetUserId(), ct);

    /// <summary>Wins per player in a month. Rank 1 is the king. Defaults to the current month.</summary>
    [HttpGet("king-of-the-month")]
    public Task<IReadOnlyList<MonthlyWinsRow>> KingOfTheMonth(
        Guid groupId, CancellationToken ct, [FromQuery] DateOnly? month = null) =>
        stats.GetMonthlyWinsAsync(groupId, month, User.GetUserId(), ct);

    /// <summary>A player's Elo after each match, for all games.</summary>
    [HttpGet("rating-history")]
    public Task<IReadOnlyList<RatingPoint>> RatingHistory(
        Guid groupId, [FromQuery] Guid playerId, CancellationToken ct) =>
        stats.GetRatingHistoryAsync(groupId, playerId, User.GetUserId(), ct);
}
