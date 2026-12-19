using GameNight.Api.Auth;
using GameNight.Api.Contracts;
using GameNight.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GameNight.Api.Controllers;

/// <summary>
/// The only endpoints that can be called without a token. Controllers stay thin on purpose: they translate
/// between HTTP and the services, which hold the rules and can be tested and reused without HTTP.
/// </summary>
[ApiController]
[AllowAnonymous]
[EnableRateLimiting(AuthSetup.AuthRateLimit)]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    /// <summary>Creates an account and logs in directly.</summary>
    [HttpPost("register")]
    public Task<AuthResponse> Register(RegisterRequest request, CancellationToken ct) => auth.RegisterAsync(request, ct);

    /// <summary>Returns a JWT to send as "Authorization: Bearer ..." on all other requests.</summary>
    [HttpPost("login")]
    public Task<AuthResponse> Login(LoginRequest request, CancellationToken ct) => auth.LoginAsync(request, ct);
}
