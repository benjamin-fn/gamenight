using System.Security.Cryptography;
using GameNight.Api.Contracts;
using GameNight.Api.Data;
using GameNight.Api.Domain;
using GameNight.Api.Hubs;
using GameNight.Api.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace GameNight.Api.Services;

public class GroupService(GameNightDbContext db, GroupAccess access, GroupNotifier notifier, ILogger<GroupService> logger)
{
    // No 0/O or 1/I/L: the codes are read aloud and typed on phones.
    private const string CodeAlphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public async Task<List<GroupSummary>> ListAsync(Guid userId, CancellationToken ct) =>
        await db.Groups
            .Where(g => g.Members.Any(m => m.UserId == userId))
            .OrderBy(g => g.Name)
            .Select(g => new GroupSummary(g.Id, g.Name, g.Members.Count, g.Games.Count))
            .ToListAsync(ct);

    public async Task<GroupDetails> GetAsync(Guid groupId, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);
        return await db.Groups
            .Where(g => g.Id == groupId)
            .Select(g => new GroupDetails(
                g.Id,
                g.Name,
                g.InviteCode,
                g.Members.OrderBy(m => m.User.DisplayName)
                    .Select(m => new UserResponse(m.UserId, m.User.DisplayName)).ToList(),
                g.Games.OrderBy(x => x.Name).Select(x => new GameResponse(x.Id, x.Name, x.Type)).ToList()))
            .SingleAsync(ct);
    }

    public async Task<GroupDetails> CreateAsync(string name, Guid userId, CancellationToken ct)
    {
        var group = new Group { Name = name.Trim(), InviteCode = CreateInviteCode(), CreatedById = userId };
        group.Members.Add(new GroupMember { UserId = userId });
        db.Groups.Add(group);
        await db.SaveOrConflictAsync("Could not create a unique invite code. Please try again.", ct);

        logger.LogInformation("Group {GroupId} created by {UserId}", group.Id, userId);
        return await GetAsync(group.Id, userId, ct);
    }

    public async Task<GroupDetails> JoinAsync(string inviteCode, Guid userId, CancellationToken ct)
    {
        var code = inviteCode.Trim().ToUpperInvariant();
        var group = await db.Groups.SingleOrDefaultAsync(g => g.InviteCode == code, ct)
            ?? throw AppException.NotFound("No group has that invite code.");

        if (await access.IsMemberAsync(group.Id, userId, ct))
            throw AppException.Conflict("You are already a member of this group.");

        db.GroupMembers.Add(new GroupMember { GroupId = group.Id, UserId = userId });
        await db.SaveOrConflictAsync("You are already a member of this group.", ct);

        logger.LogInformation("User {UserId} joined group {GroupId}", userId, group.Id);
        await notifier.GroupChangedAsync(group.Id);
        return await GetAsync(group.Id, userId, ct);
    }

    public async Task<GameResponse> AddGameAsync(
        Guid groupId, CreateGameRequest request, Guid userId, CancellationToken ct)
    {
        await access.RequireMemberAsync(groupId, userId, ct);

        var name = request.Name.Trim();
        // The index is case-sensitive, but "fifa" next to "FIFA" would still be a mistake.
        if (await db.Games.AnyAsync(g => g.GroupId == groupId && g.Name.ToLower() == name.ToLower(), ct))
            throw AppException.Conflict("The group already has a game with that name.");

        var game = new Game { GroupId = groupId, Name = name, Type = request.Type!.Value };
        db.Games.Add(game);
        await db.SaveOrConflictAsync("The group already has a game with that name.", ct);

        logger.LogInformation("Game {GameId} ({GameName}) added to group {GroupId}", game.Id, game.Name, groupId);
        await notifier.GroupChangedAsync(groupId);
        return new GameResponse(game.Id, game.Name, game.Type);
    }

    /// <summary>The code is the only thing that protects a group, so it must not be guessable.</summary>
    private static string CreateInviteCode() => RandomNumberGenerator.GetString(CodeAlphabet, 8);
}
