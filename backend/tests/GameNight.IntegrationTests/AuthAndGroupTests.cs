using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using GameNight.Api.Contracts;
using GameNight.Api.Domain;

namespace GameNight.IntegrationTests;

[Collection("api")]
public class AuthAndGroupTests(ApiFixture api)
{
    [Fact]
    public async Task Login_works_regardless_of_email_casing_and_rejects_a_wrong_password()
    {
        var client = api.CreateClient();
        var email = $"casing-{Guid.NewGuid():N}@example.com";
        await (await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(email, "Casey", "correct-horse")))
            .ReadAsync<AuthResponse>();

        var ok = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email.ToUpperInvariant(), "correct-horse"));
        var wrong = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, "wrong-password"));

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
    }

    [Fact]
    public async Task The_same_email_cannot_register_twice()
    {
        var client = api.CreateClient();
        var request = new RegisterRequest($"twice-{Guid.NewGuid():N}@example.com", "Twice", "correct-horse");
        await client.PostAsJsonAsync("/api/auth/register", request);

        var second = await client.PostAsJsonAsync("/api/auth/register", request);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Requests_without_a_valid_token_are_rejected()
    {
        var client = api.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/groups")).StatusCode);

        // Changing one character in the payload must invalidate the signature.
        var parts = (await api.RegisterAsync("Mallory")).Token.Split('.');
        parts[1] = (parts[1][0] == 'a' ? 'b' : 'a') + parts[1][1..];
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", string.Join('.', parts));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/groups")).StatusCode);
    }

    [Fact]
    public async Task Friends_join_with_the_invite_code_and_see_the_games()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna", "Bo");

        var details = await group.Users[1].GetAsync<GroupDetails>($"/api/groups/{group.Id}");

        Assert.Equal(["Anna", "Bo"], details.Members.Select(m => m.DisplayName));
        Assert.Equal("Game", Assert.Single(details.Games).Name);
    }

    [Fact]
    public async Task Outsiders_cannot_see_or_change_a_group()
    {
        var group = await api.CreateGroupAsync(GameType.OneVsOne, "Anna");
        var outsider = await api.RegisterAsync("Eve");

        var read = await outsider.Client.GetAsync($"/api/groups/{group.Id}");
        var write = await outsider.Client.PostAsJsonAsync(
            $"/api/groups/{group.Id}/games", new CreateGameRequest("Chess", GameType.OneVsOne), ApiFixture.Json);

        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, write.StatusCode);
    }
}
