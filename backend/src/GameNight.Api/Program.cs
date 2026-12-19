using System.Text.Json.Serialization;
using GameNight.Api.Auth;
using GameNight.Api.Data;
using GameNight.Api.Data.Seed;
using GameNight.Api.Hubs;
using GameNight.Api.Infrastructure;
using GameNight.Api.Services;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Structured logging: every log line is an event with named properties instead of only text. Production
// writes compact JSON to stdout, which is where Docker and log collectors expect to find it.
builder.Services.AddSerilog(logger => logger.ReadFrom.Configuration(builder.Configuration));

builder.Services.AddDbContext<GameNightDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddControllers().AddJsonOptions(options =>
    // "OneVsOne" in JSON is easier to read and safer to extend than 0 and 1.
    options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AppExceptionHandler>();
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");
builder.Services.AddGameNightAuth(builder.Configuration);
builder.Services.AddGameNightSwagger();

// Scoped, because they share the request's DbContext and with it the same transaction.
builder.Services.AddScoped<GroupAccess>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<GroupService>();
builder.Services.AddScoped<MatchService>();
builder.Services.AddScoped<StatsService>();
builder.Services.AddScoped<TournamentService>();
builder.Services.AddScoped<DemoSeeder>();

builder.Services.AddSignalR();
builder.Services.AddSingleton<GroupNotifier>();

var app = builder.Build();

// Order matters: the real client address must be known before anything logs or rate limits on it.
app.UseForwardedHeaders();
app.UseSerilogRequestLogging();
app.UseExceptionHandler();

// Swagger lives under /api because nginx only forwards /api and /hubs to this container.
app.UseSwagger(options => options.RouteTemplate = "api/swagger/{documentName}/swagger.json");
app.UseSwaggerUI(options =>
{
    options.RoutePrefix = "api/swagger";
    options.SwaggerEndpoint("v1/swagger.json", "GameNight API v1");
});

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapControllers();
// Without CloseOnAuthenticationExpiration, a WebSocket opened with a valid token would keep receiving
// updates after the token has expired, for as long as the tab stays open.
app.MapHub<GroupHub>("/hubs/group", options => options.CloseOnAuthenticationExpiration = true);
app.MapHealthChecks("/health").AllowAnonymous();

await app.MigrateDatabaseAsync();
await app.RunAsync();
