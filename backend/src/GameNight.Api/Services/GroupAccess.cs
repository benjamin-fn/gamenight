using GameNight.Api.Data;
using GameNight.Api.Domain;
using GameNight.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GameNight.Api.Services;

/// <summary>The one place that decides who may see a group, used by both the controllers and the SignalR hub.</summary>
public class GroupAccess(GameNightDbContext db)
{
    public Task<bool> IsMemberAsync(Guid groupId, Guid userId, CancellationToken ct) =>
        db.GroupMembers.AnyAsync(m => m.GroupId == groupId && m.UserId == userId, ct);

    /// <summary>Outsiders get the same 404 as for a missing group, so nobody can probe which ids exist.</summary>
    public async Task RequireMemberAsync(Guid groupId, Guid userId, CancellationToken ct)
    {
        if (!await IsMemberAsync(groupId, userId, ct))
            throw AppException.NotFound("Group not found.");
    }

    /// <summary>Filters on the group as well as the id, so a game from another group cannot be reached.</summary>
    public async Task<Game> GetGameAsync(Guid groupId, Guid gameId, CancellationToken ct) =>
        await db.Games.SingleOrDefaultAsync(g => g.Id == gameId && g.GroupId == groupId, ct)
        ?? throw AppException.NotFound("Game not found.");
}
