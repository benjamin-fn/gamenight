using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using GameNight.Api.Contracts;
using GameNight.Api.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace GameNight.IntegrationTests;

/// <summary>
/// Starts the real API against a throwaway PostgreSQL container. An in-memory database would be faster but
/// cannot run window functions or row locks, which are exactly the parts worth testing.
/// </summary>
public class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    public Task InitializeAsync() => _postgres.StartAsync();

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", _postgres.GetConnectionString());
        builder.UseSetting("Jwt:Key", "integration-tests-only-key-0123456789");
        builder.UseSetting("App:RequestsPerMinute", "10000");
        builder.UseSetting("App:AuthRequestsPerMinute", "10000");
        builder.UseSetting("Serilog:MinimumLevel:Default", "Warning");
    }

    /// <summary>Registers a new user and returns a client that is logged in as that user.</summary>
    public async Task<TestUser> RegisterAsync(string name)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register",
            new RegisterRequest($"{name}-{Guid.NewGuid():N}@example.com", name, "correct-horse"));
        var auth = await response.ReadAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return new TestUser(auth.User.Id, name, auth.Token, client);
    }

    /// <summary>Creates a group with one game. The first user owns it and the rest join with the code.</summary>
    public async Task<TestGroup> CreateGroupAsync(GameType type, params string[] names)
    {
        var users = new List<TestUser>();
        foreach (var name in names)
            users.Add(await RegisterAsync(name));

        var group = await users[0].PostAsync<GroupDetails>("/api/groups", new CreateGroupRequest("Test crew"));
        foreach (var user in users.Skip(1))
            await user.PostAsync<GroupDetails>("/api/groups/join", new JoinGroupRequest(group.InviteCode));

        var game = await users[0].PostAsync<GameResponse>(
            $"/api/groups/{group.Id}/games", new CreateGameRequest("Game", type));
        return new TestGroup(group.Id, game.Id, users);
    }
}

public record TestUser(Guid Id, string Name, string Token, HttpClient Client)
{
    public async Task<T> GetAsync<T>(string url) => await (await Client.GetAsync(url)).ReadAsync<T>();

    public async Task<T> PostAsync<T>(string url, object body) =>
        await (await Client.PostAsJsonAsync(url, body, ApiFixture.Json)).ReadAsync<T>();
}

public record TestGroup(Guid Id, Guid GameId, List<TestUser> Users)
{
    public TestUser Owner => Users[0];

    /// <summary>Logs a match where each number is the placement of the user at the same position.</summary>
    public Task<MatchResponse> PlayAsync(params int[] placements) =>
        Owner.PostAsync<MatchResponse>($"/api/groups/{Id}/matches", Request(placements));

    public LogMatchRequest Request(params int[] placements) =>
        new(GameId, placements.Select((place, i) => new ParticipantRequest(Users[i].Id, place, null)).ToList());

    public Task<List<LeaderboardRow>> LeaderboardAsync(Guid? gameId) =>
        Owner.GetAsync<List<LeaderboardRow>>($"/api/groups/{Id}/stats/leaderboard?gameId={gameId}");
}

public static class HttpExtensions
{
    /// <summary>Includes the response body in the failure, which says far more than the status code alone.</summary>
    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, $"{(int)response.StatusCode}: {body}");
        return JsonSerializer.Deserialize<T>(body, ApiFixture.Json)!;
    }
}

/// <summary>One container for all tests. They stay independent because every test makes its own group.</summary>
[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture>;
