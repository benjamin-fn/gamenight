using System.ComponentModel.DataAnnotations;

namespace GameNight.Api.Contracts;

public record RegisterRequest(
    [Required, EmailAddress, StringLength(200)] string Email,
    [Required, StringLength(40, MinimumLength = 2)] string DisplayName,
    // The upper limit keeps someone from sending megabytes of text to a deliberately slow hash function.
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest([Required, StringLength(200)] string Email, [Required, StringLength(100)] string Password);

public record UserResponse(Guid Id, string DisplayName);

public record AuthResponse(string Token, DateTime ExpiresAt, UserResponse User);
