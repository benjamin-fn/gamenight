using GameNight.Api.Auth;
using GameNight.Api.Contracts;
using GameNight.Api.Data;
using GameNight.Api.Domain;
using GameNight.Api.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GameNight.Api.Services;

public class AuthService(
    GameNightDbContext db, TokenService tokens, IPasswordHasher<User> hasher, ILogger<AuthService> logger)
{
    // A real hash of a random value. See LoginAsync for why it exists.
    private static readonly Lazy<string> DummyHash = new(() =>
        new PasswordHasher<User>().HashPassword(null!, Guid.NewGuid().ToString()));

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct)
    {
        var email = Normalize(request.Email);
        if (await db.Users.AnyAsync(u => u.Email == email, ct))
            throw AppException.Conflict("That email address is already registered.");

        var user = new User { Email = email, DisplayName = request.DisplayName.Trim() };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user);

        // Two simultaneous requests can both pass the check above. The unique index decides the winner.
        await db.SaveOrConflictAsync("That email address is already registered.", ct);

        logger.LogInformation("User {UserId} registered", user.Id);
        return CreateResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var email = Normalize(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email, ct);

        // Verify a hash even when the user does not exist. Otherwise unknown addresses would answer
        // noticeably faster, and that difference tells an attacker which emails are registered.
        var result = hasher.VerifyHashedPassword(user!, user?.PasswordHash ?? DummyHash.Value, request.Password);
        if (user is null || result == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Failed login attempt");
            throw new AppException(StatusCodes.Status401Unauthorized, "Wrong email or password.");
        }

        return CreateResponse(user);
    }

    private AuthResponse CreateResponse(User user)
    {
        var (token, expiresAt) = tokens.Create(user);
        return new AuthResponse(token, expiresAt, new UserResponse(user.Id, user.DisplayName));
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
