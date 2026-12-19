using System.ComponentModel.DataAnnotations;

namespace GameNight.Api.Contracts;

/// <param name="Placement">1 is best. Give players the same placement for a draw.</param>
public record ParticipantRequest(Guid UserId, [Range(1, 100)] int Placement, [Range(-1_000_000, 1_000_000)] int? Score);

public record LogMatchRequest(
    Guid GameId, [Required, MinLength(2), MaxLength(20)] IReadOnlyList<ParticipantRequest> Participants);

public record ParticipantResponse(
    Guid UserId, string DisplayName, int Placement, int? Score, int RatingBefore, int RatingAfter);

public record MatchResponse(
    long Id, Guid GameId, string GameName, DateTime PlayedAt, IReadOnlyList<ParticipantResponse> Participants);
