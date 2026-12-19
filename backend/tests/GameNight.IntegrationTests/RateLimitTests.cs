using System.Net;
using System.Net.Http.Json;
using GameNight.Api.Contracts;
using Microsoft.AspNetCore.Hosting;

namespace GameNight.IntegrationTests;

[Collection("api")]
public class RateLimitTests(ApiFixture api)
{
    [Fact]
    public async Task Login_attempts_are_limited()
    {
        using var limited = api.WithWebHostBuilder(b => b.UseSetting("App:AuthRequestsPerMinute", "3"));
        var client = limited.CreateClient();

        var statuses = new List<HttpStatusCode>();
        for (var i = 0; i < 4; i++)
            statuses.Add((await client.PostAsJsonAsync(
                "/api/auth/login", new LoginRequest("nobody@example.com", "wrong"))).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, statuses[0]);
        Assert.Equal(HttpStatusCode.TooManyRequests, statuses[^1]);
    }

    [Fact]
    public async Task One_user_hitting_the_limit_does_not_affect_another()
    {
        var (busy, calm) = (await api.RegisterAsync("Busy"), await api.RegisterAsync("Calm"));
        using var limited = api.WithWebHostBuilder(b => b.UseSetting("App:RequestsPerMinute", "3"));

        async Task<HttpStatusCode> GetGroupsAsync(TestUser user)
        {
            var client = limited.CreateClient();
            client.DefaultRequestHeaders.Authorization = user.Client.DefaultRequestHeaders.Authorization;
            return (await client.GetAsync("/api/groups")).StatusCode;
        }

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.OK, await GetGroupsAsync(busy));

        Assert.Equal(HttpStatusCode.TooManyRequests, await GetGroupsAsync(busy));
        Assert.Equal(HttpStatusCode.OK, await GetGroupsAsync(calm));
    }
}
