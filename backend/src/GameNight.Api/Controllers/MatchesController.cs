using GameNight.Api.Auth;
using GameNight.Api.Contracts;
using GameNight.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameNight.Api.Controllers;

/// <summary>Logging and listing matches. Any member can log a match, also one they did not play in.</summary>
[ApiController]
[Route("api/groups/{groupId:guid}/matches")]
public class MatchesController(MatchService matches) : ControllerBase
{
    /// <summary>The latest matches, newest first. At most 100.</summary>
    [HttpGet]
    public Task<List<MatchResponse>> List(
        Guid groupId, CancellationToken ct, [FromQuery] Guid? gameId = null, [FromQuery] int take = 20) =>
        matches.ListAsync(groupId, gameId, take, User.GetUserId(), ct);

    /// <summary>Logs a match, updates the Elo ratings and notifies everyone in the group.</summary>
    [HttpPost]
    public Task<MatchResponse> Log(Guid groupId, LogMatchRequest request, CancellationToken ct) =>
        matches.LogAsync(groupId, request, User.GetUserId(), ct);
}
