using System.Net;
using System.Net.Http.Json;
using GameNight.Api.Contracts;
using GameNight.Api.Domain;

namespace GameNight.IntegrationTests;

[Collection("api")]
public class MatchTests(ApiFixture api)
{
    [Fact]
    public async Task Logging_a_match_updates_ratings_and_the_leaderboard()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");

        var match = await group.PlayAsync(1, 2);
        var board = await group.LeaderboardAsync(group.GameId);

        Assert.Equal([1016, 984], match.Participants.Select(p => p.RatingAfter));
        Assert.Equal([("Anna", 1, 1016, 1), ("Bo", 2, 984, 0)],
            board.Select(r => (r.DisplayName, r.Rank, r.Rating, r.Wins)));
    }

    [Fact]
    public async Task Matches_logged_at_the_same_time_all_count()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");

        // Without the lock on the game, several of these would start from the same rating.
        await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => group.PlayAsync(1, 2)));

        var history = await group.Owner.GetAsync<List<MatchResponse>>($"/api/groups/{group.Id}/matches");
        var annas = history.OrderBy(m => m.Id).Select(m => m.Participants.Single(p => p.DisplayName == "Anna")).ToList();

        Assert.Equal(12, annas.Count);
        for (var i = 1; i < annas.Count; i++)
            Assert.Equal(annas[i - 1].RatingAfter, annas[i].RatingBefore);
        Assert.Equal(annas[^1].RatingAfter, (await group.LeaderboardAsync(group.GameId))[0].Rating);
    }

    [Fact]
    public async Task Shared_placements_are_stored_the_same_way_however_they_are_entered()
    {
        var group = await api.CreateGroupAsync(GameType.Multiplayer, "Anna", "Bo", "Cleo", "Dan");

        var match = await group.PlayAsync(1, 2, 2, 3);

        Assert.Equal([1, 2, 2, 4], match.Participants.Select(p => p.Placement));
    }

    [Fact]
    public async Task Invalid_matches_are_rejected()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo", "Cleo");
        var (anna, bo) = (group.Users[0].Id, group.Users[1].Id);
        var outsider = await api.RegisterAsync("Eve");

        LogMatchRequest Match(params ParticipantRequest[] players) => new(group.GameId, players);
        var invalid = new[]
        {
            group.Request(1, 2, 3),                                  // three players in a 1v1 game
            Match(new(anna, 1, null), new(anna, 2, null)),           // the same player twice
            Match(new(anna, 1, null), new(outsider.Id, 2, null)),    // not a member
            Match(new(anna, 1, 0), new(bo, 2, 3)),                   // the winner has the lower score
            Match(new(anna, 0, null), new(bo, 1, null)),             // placements start at 1
        };

        foreach (var request in invalid)
        {
            var response = await group.Owner.Client.PostAsJsonAsync($"/api/groups/{group.Id}/matches", request);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        Assert.Empty(await group.LeaderboardAsync(null));
    }

    [Fact]
    public async Task Outsiders_cannot_log_matches_or_read_statistics()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");
        var outsider = (await api.RegisterAsync("Eve")).Client;
        var url = $"/api/groups/{group.Id}";
        var (a, b) = (group.Users[0].Id, group.Users[1].Id);

        Assert.Equal(HttpStatusCode.NotFound, (await outsider.PostAsJsonAsync($"{url}/matches", group.Request(1, 2))).StatusCode);
        foreach (var path in new[]
                 {
                     "matches", "tournaments", "stats/leaderboard", "stats/king-of-the-month",
                     $"stats/rating-history?playerId={a}", $"stats/head-to-head?playerA={a}&playerB={b}",
                 })
            Assert.Equal(HttpStatusCode.NotFound, (await outsider.GetAsync($"{url}/{path}")).StatusCode);
    }
}
