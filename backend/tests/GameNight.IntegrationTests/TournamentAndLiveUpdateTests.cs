using System.Net;
using System.Net.Http.Json;
using GameNight.Api.Contracts;
using GameNight.Api.Domain;
using GameNight.Api.Hubs;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;

namespace GameNight.IntegrationTests;

[Collection("api")]
public class TournamentAndLiveUpdateTests(ApiFixture api)
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task A_tournament_can_be_played_from_start_to_finish()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo", "Cleo");
        var tournament = await CreateTournamentAsync(group);

        // Three players in a bracket for four: one starts in the final.
        Assert.Single(tournament.Matches, m => m.IsBye);

        while (tournament.Matches.FirstOrDefault(m => m is { WinnerId: null, PlayerA: not null, PlayerB: not null }) is { } next)
            tournament = await group.Owner.PostAsync<TournamentResponse>(
                ResultUrl(group, tournament, next), new TournamentResultRequest(next.PlayerB!.Id, 1, 2));

        Assert.Equal(TournamentStatus.Completed, tournament.Status);
        Assert.NotNull(tournament.Winner);
        // The two matches that were played count for Elo. The bye does not.
        Assert.Equal(2, (await group.LeaderboardAsync(group.GameId)).Sum(r => r.Wins));
    }

    [Fact]
    public async Task A_result_can_only_be_reported_once()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");
        var tournament = await CreateTournamentAsync(group);
        var final = tournament.Matches.Single();

        var attempts = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => group.Owner.Client.PostAsJsonAsync(
            ResultUrl(group, tournament, final), new TournamentResultRequest(final.PlayerA!.Id, null, null))));

        Assert.Single(attempts, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(3, attempts.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(1, (await group.LeaderboardAsync(group.GameId)).Sum(r => r.Wins));
    }

    [Fact]
    public async Task Members_get_live_updates_when_someone_else_logs_a_match()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");
        await using var connection = Connect(group.Users[1]);
        var received = new TaskCompletionSource<MatchLoggedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<MatchLoggedEvent>("MatchLogged", received.SetResult);
        await connection.StartAsync();
        await connection.InvokeAsync("JoinGroup", group.Id);

        var match = await group.PlayAsync(1, 2);
        var update = await received.Task.WaitAsync(Timeout);

        Assert.Equal((match.Id, "Anna won Game"), (update.MatchId, update.Summary));
    }

    [Fact]
    public async Task Members_get_live_updates_when_the_bracket_changes()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");
        await using var connection = Connect(group.Users[1]);
        var received = new TaskCompletionSource<TournamentUpdatedEvent>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<TournamentUpdatedEvent>("TournamentUpdated", e => received.TrySetResult(e));
        await connection.StartAsync();
        await connection.InvokeAsync("JoinGroup", group.Id);

        var tournament = await CreateTournamentAsync(group);

        Assert.Equal(tournament.Id, (await received.Task.WaitAsync(Timeout)).TournamentId);
    }

    [Fact]
    public async Task Outsiders_cannot_listen_to_a_group()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna");
        await using var connection = Connect(await api.RegisterAsync("Eve"));
        await connection.StartAsync();

        await Assert.ThrowsAsync<HubException>(() => connection.InvokeAsync("JoinGroup", group.Id));
    }

    private static Task<TournamentResponse> CreateTournamentAsync(TestGroup group) =>
        group.Owner.PostAsync<TournamentResponse>($"/api/groups/{group.Id}/tournaments",
            new CreateTournamentRequest("Cup", group.GameId, group.Users.Select(u => u.Id).ToList()));

    private static string ResultUrl(TestGroup group, TournamentResponse tournament, BracketMatchResponse match) =>
        $"/api/groups/{group.Id}/tournaments/{tournament.Id}/matches/{match.Id}/result";

    /// <summary>The in-memory test server has no network, so this uses long polling instead of a WebSocket.</summary>
    private HubConnection Connect(TestUser user) => new HubConnectionBuilder()
        .WithUrl(new Uri(api.Server.BaseAddress, "hubs/group"), options =>
        {
            options.Transports = HttpTransportType.LongPolling;
            options.HttpMessageHandlerFactory = _ => api.Server.CreateHandler();
            options.AccessTokenProvider = () => Task.FromResult<string?>(user.Token);
        })
        .Build();
}
