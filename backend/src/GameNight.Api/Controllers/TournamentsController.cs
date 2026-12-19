using GameNight.Api.Auth;
using GameNight.Api.Contracts;
using GameNight.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GameNight.Api.Controllers;

/// <summary>Knockout tournaments. Everyone viewing the bracket is notified after each change.</summary>
[ApiController]
[Route("api/groups/{groupId:guid}/tournaments")]
public class TournamentsController(TournamentService tournaments) : ControllerBase
{
    /// <summary>All tournaments in the group, newest first.</summary>
    [HttpGet]
    public Task<List<TournamentSummary>> List(Guid groupId, CancellationToken ct) =>
        tournaments.ListAsync(groupId, User.GetUserId(), ct);

    /// <summary>One tournament with its whole bracket.</summary>
    [HttpGet("{tournamentId:guid}")]
    public Task<TournamentResponse> Get(Guid groupId, Guid tournamentId, CancellationToken ct) =>
        tournaments.GetAsync(groupId, tournamentId, User.GetUserId(), ct);

    /// <summary>Creates a bracket seeded by Elo. The best players get a bye if the number is uneven.</summary>
    [HttpPost]
    public Task<TournamentResponse> Create(Guid groupId, CreateTournamentRequest request, CancellationToken ct) =>
        tournaments.CreateAsync(groupId, request, User.GetUserId(), ct);

    /// <summary>Reports a result and moves the winner to the next round.</summary>
    [HttpPost("{tournamentId:guid}/matches/{matchId:guid}/result")]
    public Task<TournamentResponse> ReportResult(
        Guid groupId, Guid tournamentId, Guid matchId, TournamentResultRequest request, CancellationToken ct) =>
        tournaments.ReportResultAsync(groupId, tournamentId, matchId, request, User.GetUserId(), ct);
}
