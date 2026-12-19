using GameNight.Api.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GameNight.Api.Infrastructure;

/// <summary>
/// The API is useless without its database, so "healthy" means both are up. Docker Compose uses this to
/// hold back nginx until requests can actually be answered.
/// </summary>
public class DatabaseHealthCheck(GameNightDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default) =>
        await db.Database.CanConnectAsync(ct)
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("Cannot connect to PostgreSQL.");
}
