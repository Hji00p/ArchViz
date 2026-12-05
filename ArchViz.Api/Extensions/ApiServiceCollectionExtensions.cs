using ArchViz.Api.Realtime;
using ArchViz.Application.Communication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace ArchViz.Api.Extensions;

/// <summary>The HTTP side of the API: Swagger, JWT sign-in, CORS for the frontend, and SignalR.</summary>
public static class ApiServiceCollectionExtensions
{
    public const string FrontendCorsPolicy = "Frontend";

    /// <summary>Swagger UI with an "Authorize" button that takes a bearer token.</summary>
    public static IServiceCollection AddSwaggerWithBearerToken(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Enter your access token."
            });

            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }

    /// <summary>Validates the access tokens that AccessTokenService issues (HS256, issuer, audience, lifetime).</summary>
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        var key = Required(configuration, "Jwt:Key", "JWT signing key is missing. Configure Jwt:Key in User Secrets.");
        var issuer = Required(configuration, "Jwt:Issuer", "JWT issuer is missing.");
        var audience = Required(configuration, "Jwt:Audience", "JWT audience is missing.");

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(key)),
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256]
                };

                // Browsers cannot set headers on WebSocket connections, so SignalR sends
                // the token in the query string. Accept it only for the hub path.
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var token = context.Request.Query["access_token"];
                        if (!string.IsNullOrEmpty(token) &&
                            context.HttpContext.Request.Path.StartsWithSegments(NotificationsHub.Path))
                        {
                            context.Token = token;
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();
        return services;
    }

    /// <summary>
    /// The frontend runs on another origin, so the browser needs CORS. Credentials are allowed
    /// because SignalR uses them; that is why origins must be listed and cannot be "*".
    /// </summary>
    public static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:5173", "http://localhost:3000"];

        return services.AddCors(options => options.AddPolicy(FrontendCorsPolicy, policy => policy
            .WithOrigins(allowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));
    }

    /// <summary>
    /// Real-time notifications. With ConnectionStrings:Redis, several API instances share
    /// SignalR connections through Redis; without it, one instance works on its own.
    /// </summary>
    public static IServiceCollection AddRealtimeNotifications(
        this IServiceCollection services, IConfiguration configuration)
    {
        var signalR = services.AddSignalR();
        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
        {
            signalR.AddStackExchangeRedis(redis, options => options.Configuration.ChannelPrefix =
                StackExchange.Redis.RedisChannel.Literal("archviz"));
        }

        services.AddSingleton<INotificationPublisher, SignalRNotificationPublisher>();
        return services;
    }

    private static string Required(IConfiguration configuration, string key, string error) =>
        configuration[key] ?? throw new InvalidOperationException(error);
}
