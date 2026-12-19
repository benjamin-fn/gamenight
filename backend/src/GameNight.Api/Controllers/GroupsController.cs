using GameNight.Api.Auth;
using GameNight.Api.Contracts;
using GameNight.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GameNight.Api.Controllers;

/// <summary>
/// Groups, invites and the games a group plays. Everything else in the app belongs to a group, so the
/// group id is part of nearly every URL and membership is checked on every call.
/// </summary>
[ApiController]
[Route("api/groups")]
public class GroupsController(GroupService groups) : ControllerBase
{
    /// <summary>Groups the current user belongs to.</summary>
    [HttpGet]
    public Task<List<GroupSummary>> List(CancellationToken ct) => groups.ListAsync(User.GetUserId(), ct);

    /// <summary>One group with its members, games and invite code.</summary>
    [HttpGet("{groupId:guid}")]
    public Task<GroupDetails> Get(Guid groupId, CancellationToken ct) => groups.GetAsync(groupId, User.GetUserId(), ct);

    /// <summary>Creates a group with the current user as its first member.</summary>
    [HttpPost]
    public Task<GroupDetails> Create(CreateGroupRequest request, CancellationToken ct) =>
        groups.CreateAsync(request.Name, User.GetUserId(), ct);

    /// <summary>Joins a group with an invite code.</summary>
    /// <remarks>Rate limited like login, because an invite code works like a password for the group.</remarks>
    [HttpPost("join")]
    [EnableRateLimiting(AuthSetup.AuthRateLimit)]
    public Task<GroupDetails> Join(JoinGroupRequest request, CancellationToken ct) =>
        groups.JoinAsync(request.InviteCode, User.GetUserId(), ct);

    /// <summary>Adds a game, either 1v1 or multiplayer with placements.</summary>
    [HttpPost("{groupId:guid}/games")]
    public Task<GameResponse> AddGame(Guid groupId, CreateGameRequest request, CancellationToken ct) =>
        groups.AddGameAsync(groupId, request, User.GetUserId(), ct);
}
