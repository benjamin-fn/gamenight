using GameNight.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GameNight.Api.Infrastructure;

public static class DbContextExtensions
{
    /// <summary>
    /// Saves, and reports a violated unique index as a 409 with a readable message. The database is the
    /// only place that can enforce uniqueness when two requests arrive at the same time.
    /// </summary>
    public static async Task SaveOrConflictAsync(this GameNightDbContext db, string message, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (e.InnerException is PostgresException
                                          { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw AppException.Conflict(message);
        }
    }
}
