using System.ComponentModel.DataAnnotations;
using GameNight.Api.Domain;

namespace GameNight.Api.Contracts;

public record CreateGroupRequest([Required, StringLength(60, MinimumLength = 2)] string Name);

public record JoinGroupRequest([Required, StringLength(12)] string InviteCode);

public record CreateGameRequest([Required, StringLength(60, MinimumLength = 1)] string Name, [Required] GameType? Type);

public record GroupSummary(Guid Id, string Name, int MemberCount, int GameCount);

public record GameResponse(Guid Id, string Name, GameType Type);

public record GroupDetails(
    Guid Id, string Name, string InviteCode, IReadOnlyList<UserResponse> Members, IReadOnlyList<GameResponse> Games);
