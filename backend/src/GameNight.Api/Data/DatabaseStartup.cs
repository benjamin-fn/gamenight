using Microsoft.EntityFrameworkCore;

namespace GameNight.Api.Data;

public static class DatabaseStartup
{
    /// <summary>
    /// Applies pending migrations at startup so "docker compose up" is the only setup step. EF takes a
    /// lock while migrating, so this stays safe even if two API containers start at once.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("Default")))
            throw new InvalidOperationException("ConnectionStrings:Default is missing. Set ConnectionStrings__Default.");

        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GameNightDbContext>();
        await db.Database.MigrateAsync();
    }
}
