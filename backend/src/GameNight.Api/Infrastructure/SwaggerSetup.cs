using Microsoft.OpenApi;

namespace GameNight.Api.Infrastructure;

public static class SwaggerSetup
{
    public static IServiceCollection AddGameNightSwagger(this IServiceCollection services) =>
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "GameNight API", Version = "v1" });
            options.IncludeXmlComments(Path.Combine(AppContext.BaseDirectory, "GameNight.Api.xml"));

            // Adds the Authorize button, so protected endpoints can be tried from the browser.
            options.AddSecurityDefinition("bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Log in through /api/auth/login and paste the token here.",
            });
            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("bearer", document)] = [],
            });
        });
}
