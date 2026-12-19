using System.Text;
using System.Threading.RateLimiting;
using GameNight.Api.Domain;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace GameNight.Api.Auth;

public static class AuthSetup
{
    public const string AuthRateLimit = "auth";

    public static IServiceCollection AddGameNightAuth(this IServiceCollection services, IConfiguration configuration)
    {
        // Fail at startup instead of on the first login if the key is missing or too short.
        services.AddOptions<JwtOptions>().BindConfiguration("Jwt").ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<TokenService>();

        // PBKDF2 with a random salt per user. Only the hasher is taken from ASP.NET Identity, because the
        // rest of that framework (roles, cookies, lockout tables) is more than this app needs.
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                // Keep claim names as they are in the token ("sub") instead of the long XML-era names.
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    // Pin the algorithm so a token cannot choose a weaker one for itself.
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ClockSkew = TimeSpan.FromSeconds(30),
                };

                bearer.Events = new JwtBearerEvents
                {
                    // Browsers cannot set an Authorization header on a WebSocket, so the SignalR client
                    // sends the token in the query string. Query strings easily end up in logs, so this is
                    // accepted for the hubs only, and both nginx and the API leave it out of theirs.
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                            context.Token = token;
                        return Task.CompletedTask;
                    },
                };
            });

        // Secure by default: an endpoint is closed unless it says [AllowAnonymous], so a forgotten
        // attribute gives a 401 instead of a data leak.
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        // Slows down password guessing. The limit is per client address.
        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(AuthRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = configuration.GetValue("App:AuthRequestsPerMinute", 20),
                    Window = TimeSpan.FromMinutes(1),
                }));
        });

        // Behind nginx every request seems to come from the proxy, which would make the rate limit shared
        // by everyone. Trusting the header from any sender is fine only because the API port is never
        // published: nginx is the one thing that can reach it, and it overwrites the header.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }
}
