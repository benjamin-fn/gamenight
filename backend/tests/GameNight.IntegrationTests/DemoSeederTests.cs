using System.Net.Http.Headers;
using System.Net.Http.Json;
using GameNight.Api.Contracts;
using GameNight.Api.Data;
using GameNight.Api.Data.Seed;
using GameNight.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameNight.IntegrationTests;

[Collection("api")]
public class DemoSeederTests(ApiFixture api)
{
    [Fact]
    public async Task The_demo_group_is_seeded_once_and_is_consistent()
    {
        await SeedAsync();
        await SeedAsync(); // a restart must not add a second copy

        var client = api.CreateClient();
        var auth = await (await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(DemoSeeder.LoginEmail, "demo-password"))).ReadAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var group = Assert.Single(await (await client.GetAsync("/api/groups")).ReadAsync<List<GroupSummary>>());
        Assert.Equal((7, 4), (group.MemberCount, group.GameCount));

        var tournaments = await (await client.GetAsync($"/api/groups/{group.Id}/tournaments"))
            .ReadAsync<List<TournamentSummary>>();
        Assert.Equal(
            [TournamentStatus.InProgress, TournamentStatus.Completed], tournaments.Select(t => t.Status));

        await using var scope = api.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GameNightDbContext>();
        Assert.False(await db.Matches.AnyAsync(m => m.GroupId == group.Id && m.PlayedAt > DateTime.UtcNow));

        // The stored rating must be what the player had after the newest match, for every player and game.
        var ratings = await db.PlayerRatings
            .Where(r => db.Games.Any(g => g.Id == r.GameId && g.GroupId == group.Id)).ToListAsync();
        Assert.Equal(7 * 4, ratings.Count);
        foreach (var rating in ratings)
        {
            var last = await db.Matches.Where(m => m.GameId == rating.GameId)
                .OrderByDescending(m => m.PlayedAt)
                .SelectMany(m => m.Participants.Where(p => p.UserId == rating.UserId).Select(p => new { m.PlayedAt, p.RatingAfter }))
                .OrderByDescending(x => x.PlayedAt).FirstAsync();
            Assert.Equal(last.RatingAfter, rating.Rating, 6);
        }

        // Every bracket match that has been played points to a real match.
        var played = await db.TournamentMatches.Where(m => m.PlayerBId != null && m.WinnerId != null).ToListAsync();
        Assert.All(played.Where(m => m.ScoreA != null), m => Assert.NotNull(m.MatchId));
    }

    private async Task SeedAsync()
    {
        await using var scope = api.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync("demo-password");
    }
}
