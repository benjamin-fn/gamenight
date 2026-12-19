using Dapper;
using GameNight.Api.Contracts;
using GameNight.Api.Data;
using GameNight.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GameNight.Api.Services;

/// <summary>
/// Runs the hand-written SQL in /database/queries. EF Core is a good fit for saving and loading entities,
/// but window functions are clearer, and easier to tune, as plain SQL. Dapper only maps the rows to
/// objects and always sends the values as parameters.
/// </summary>
public class StatsService(GameNightDbContext db, GroupAccess access, IConfiguration configuration)
{
    // Lets Dapper match the column "display_name" with the property DisplayName.
    static StatsService() => DefaultTypeMap.MatchNamesWithUnderscores = true;

    /// <param name="gameId">Null gives the overall leaderboard.</param>
    public async Task<IReadOnlyList<LeaderboardRow>> GetLeaderboardAsync(
        Guid groupId, Guid? gameId, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);
        return await QueryAsync<LeaderboardRow>(
            "queries/leaderboard.sql", new { group_id = groupId, game_id = gameId }, ct);
    }

    public async Task<IReadOnlyList<HeadToHeadRow>> GetHeadToHeadAsync(
        Guid groupId, Guid playerA, Guid playerB, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);
        if (playerA == playerB)
            throw AppException.BadRequest("Choose two different players.");

        return await QueryAsync<HeadToHeadRow>(
            "queries/head_to_head.sql", new { group_id = groupId, player_a = playerA, player_b = playerB }, ct);
    }

    /// <param name="month">Any date in the month. Null means the current month.</param>
    public async Task<IReadOnlyList<MonthlyWinsRow>> GetMonthlyWinsAsync(
        Guid groupId, DateOnly? month, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);

        // "Current month" depends on where you are: at 00:30 on the 1st in Stockholm it is still last month in UTC.
        var timeZone = configuration["App:TimeZone"] ?? "UTC";
        var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(timeZone));
        var date = month ?? DateOnly.FromDateTime(localNow);

        return await QueryAsync<MonthlyWinsRow>(
            "queries/king_of_the_month.sql",
            new { group_id = groupId, month = date.ToDateTime(TimeOnly.MinValue), time_zone = timeZone },
            ct);
    }

    public async Task<IReadOnlyList<RatingPoint>> GetRatingHistoryAsync(
        Guid groupId, Guid playerId, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);
        return await QueryAsync<RatingPoint>(
            "queries/rating_history.sql", new { group_id = groupId, user_id = playerId }, ct);
    }

    private async Task<IReadOnlyList<T>> QueryAsync<T>(string file, object parameters, CancellationToken ct) =>
        (await db.Database.GetDbConnection().QueryAsync<T>(
            new CommandDefinition(SqlFiles.Read(file), parameters, cancellationToken: ct))).AsList();
}
