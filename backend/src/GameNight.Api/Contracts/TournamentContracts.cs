using System.ComponentModel.DataAnnotations;
using GameNight.Api.Domain;

namespace GameNight.Api.Contracts;

public record CreateTournamentRequest(
    [Required, StringLength(60, MinimumLength = 2)] string Name,
    Guid GameId,
    [Required, MinLength(2), MaxLength(32)] IReadOnlyList<Guid> PlayerIds);

/// <param name="WinnerId">Needed even when there are scores, since a tied game can be decided on penalties.</param>
public record TournamentResultRequest(Guid WinnerId, [Range(0, 1_000_000)] int? ScoreA, [Range(0, 1_000_000)] int? ScoreB);

public record TournamentSummary(
    Guid Id, string Name, string GameName, TournamentStatus Status, string? WinnerName, DateTime CreatedAt);

public record BracketMatchResponse(
    Guid Id, int Round, int Slot, UserResponse? PlayerA, UserResponse? PlayerB,
    int? ScoreA, int? ScoreB, Guid? WinnerId, bool IsBye);

public record TournamentResponse(
    Guid Id, string Name, Guid GameId, string GameName, TournamentStatus Status, UserResponse? Winner,
    IReadOnlyList<BracketMatchResponse> Matches);
