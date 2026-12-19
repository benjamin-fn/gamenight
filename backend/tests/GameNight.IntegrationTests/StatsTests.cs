using GameNight.Api.Contracts;
using GameNight.Api.Data;
using GameNight.Api.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace GameNight.IntegrationTests;

/// <summary>Tests the SQL in /database by playing matches and reading the statistics back.</summary>
[Collection("api")]
public class StatsTests(ApiFixture api)
{
    // W, L and D are seen from Anna's side.
    [Theory]
    [InlineData("W", 1, 1)]
    [InlineData("L", 0, 0)]
    [InlineData("WWW", 3, 3)]
    [InlineData("WWWL", 0, 3)]
    [InlineData("WWWLW", 1, 3)]
    [InlineData("WLWWLWWW", 3, 3)]
    [InlineData("WWDW", 1, 2)] // a draw ends the streak
    [InlineData("LLWW", 2, 2)]
    public async Task Streaks_follow_the_results(string results, int current, int longest)
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");
        foreach (var result in results)
            await (result switch
            {
                'W' => group.PlayAsync(1, 2),
                'L' => group.PlayAsync(2, 1),
                _ => group.PlayAsync(1, 1),
            });

        var anna = (await group.LeaderboardAsync(group.GameId)).Single(r => r.DisplayName == "Anna");

        Assert.Equal((current, longest), (anna.CurrentStreak, anna.LongestStreak));
        Assert.Equal(results.Count(r => r == 'D'), anna.Draws);
    }

    [Fact]
    public async Task The_overall_streak_continues_across_games()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");
        var chess = await group.Owner.PostAsync<GameResponse>(
            $"/api/groups/{group.Id}/games", new CreateGameRequest("Chess", GameType.OneVsOne));
        var otherGame = group with { GameId = chess.Id };

        await group.PlayAsync(1, 2);
        await otherGame.PlayAsync(1, 2);
        await group.PlayAsync(1, 2);

        Assert.Equal(2, (await group.LeaderboardAsync(group.GameId))[0].CurrentStreak);
        Assert.Equal(3, (await group.LeaderboardAsync(null))[0].CurrentStreak);
    }

    [Fact]
    public async Task The_overall_rating_is_weighted_by_matches_played()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");
        var chess = await group.Owner.PostAsync<GameResponse>(
            $"/api/groups/{group.Id}/games", new CreateGameRequest("Chess", GameType.OneVsOne));
        await group.PlayAsync(1, 2);
        await group.PlayAsync(1, 2);
        await group.PlayAsync(1, 2);
        await (group with { GameId = chess.Id }).PlayAsync(2, 1);

        var game = (await group.LeaderboardAsync(group.GameId)).Single(r => r.DisplayName == "Anna").Rating;
        var overall = (await group.LeaderboardAsync(null)).Single(r => r.DisplayName == "Anna");

        Assert.Equal((game * 3 + 984) / 4.0, overall.Rating, 1.0);
        Assert.Equal((4, 3, 1), (overall.Matches, overall.Wins, overall.Losses));
    }

    [Fact]
    public async Task Players_with_the_same_rating_share_a_rank()
    {
        var group = await api.CreateGroupAsync(GameType.Multiplayer, "Anna", "Bo", "Cleo");

        await group.PlayAsync(1, 1, 3);

        Assert.Equal([1, 1, 3], (await group.LeaderboardAsync(group.GameId)).Select(r => r.Rank));
    }

    [Fact]
    public async Task Head_to_head_compares_placements_between_the_two_players()
    {
        var group = await api.CreateGroupAsync(GameType.Multiplayer, "Anna", "Bo", "Cleo");
        await group.PlayAsync(1, 2, 3);
        await group.PlayAsync(3, 2, 1); // Cleo wins, but Bo still beats Anna
        await group.PlayAsync(2, 2, 1);
        await group.Owner.PostAsync<MatchResponse>($"/api/groups/{group.Id}/matches",
            new LogMatchRequest(group.GameId, [new(group.Users[0].Id, 1, null), new(group.Users[2].Id, 2, null)]));

        var row = Assert.Single(await group.Owner.GetAsync<List<HeadToHeadRow>>(
            $"/api/groups/{group.Id}/stats/head-to-head?playerA={group.Users[0].Id}&playerB={group.Users[1].Id}"));

        Assert.Equal((3, 1, 1, 1), (row.Matches, row.WinsA, row.WinsB, row.Draws));
    }

    [Fact]
    public async Task Rating_history_shows_the_change_after_each_match()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");
        await group.PlayAsync(1, 2);
        await group.PlayAsync(2, 1);

        var history = await group.Owner.GetAsync<List<RatingPoint>>(
            $"/api/groups/{group.Id}/stats/rating-history?playerId={group.Owner.Id}");

        Assert.Equal(1016, history[0].Rating);
        Assert.Equal(16, history[0].Change);
        Assert.Equal(history[1].Rating - history[0].Rating, history[1].Change);
        Assert.True(history[1].Change < -16); // losing to a lower rated player costs more
    }

    [Fact]
    public async Task King_of_the_month_uses_local_month_boundaries()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");

        // Stockholm is UTC+1 in winter, so 23:30 UTC on 31 January is already February there.
        await AddMatchAsync(group, new DateTime(2025, 1, 31, 22, 30, 0, DateTimeKind.Utc), winner: 0);
        await AddMatchAsync(group, new DateTime(2025, 1, 31, 23, 30, 0, DateTimeKind.Utc), winner: 1);
        await AddMatchAsync(group, new DateTime(2025, 2, 28, 22, 59, 0, DateTimeKind.Utc), winner: 1);

        var url = $"/api/groups/{group.Id}/stats/king-of-the-month?month=";
        var january = await group.Owner.GetAsync<List<MonthlyWinsRow>>(url + "2025-01-15");
        var february = await group.Owner.GetAsync<List<MonthlyWinsRow>>(url + "2025-02-15");

        Assert.Equal([("Anna", 1)], january.Select(r => (r.DisplayName, r.Wins)));
        Assert.Equal([("Bo", 2)], february.Select(r => (r.DisplayName, r.Wins)));
    }

    /// <summary>Goes around the API, which only logs matches that are played right now.</summary>
    private async Task AddMatchAsync(TestGroup group, DateTime playedAt, int winner)
    {
        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GameNightDbContext>();
        db.Matches.Add(new Match
        {
            GroupId = group.Id,
            GameId = group.GameId,
            LoggedById = group.Owner.Id,
            PlayedAt = playedAt,
            Participants = group.Users.Select((user, i) =>
                new MatchParticipant { UserId = user.Id, Placement = i == winner ? 1 : 2 }).ToList(),
        });
        await db.SaveChangesAsync();
    }
}
