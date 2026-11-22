using ArchViz.Application.Auth;
using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Application.Delivery;
using ArchViz.Application.Estimation;
using ArchViz.Application.Orders;
using ArchViz.Application.Scenes;
using ArchViz.Application.Users;
using ArchViz.Infrastructure.Auditing;
using ArchViz.Infrastructure.Identity;
using ArchViz.Infrastructure.MachineLearning;
using ArchViz.Infrastructure.Persistence;
using ArchViz.Infrastructure.Storage;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ArchViz.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Registers the database, Identity, repositories, storage, auditing, and the ML predictor.</summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<AuditSaveChangesInterceptor>();

        services.AddDbContext<ArchVizDbContext>((provider, options) => options
            .UseNpgsql(
                configuration.GetConnectionString("ArchViz")
                ?? throw new InvalidOperationException(
                    "Connection string 'ArchViz' is missing. Configure it in User Secrets."))
            .AddInterceptors(provider.GetRequiredService<AuditSaveChangesInterceptor>()));

        services.AddDataProtection();
        services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireDigit = true;
                options.Password.RequireNonAlphanumeric = true;
            })
            .AddRoles<IdentityRole>()
            .AddSignInManager()
            .AddEntityFrameworkStores<ArchVizDbContext>()
            .AddDefaultTokenProviders();

        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IOrderWorkflowRepository, OrderWorkflowRepository>();
        services.AddScoped<ISceneRepository, SceneRepository>();
        services.AddScoped<ISceneQueries>(provider => provider.GetRequiredService<ISceneRepository>());
        services.AddScoped<ISceneAssignmentRepository, SceneAssignmentRepository>();
        services.AddScoped<ISceneTimeRepository, SceneTimeRepository>();
        services.AddScoped<IEstimationRepository, EstimationRepository>();
        services.AddScoped<IDeliveryRepository, DeliveryRepository>();
        services.AddScoped<ICommunicationRepository, CommunicationRepository>();
        services.AddScoped<IAuditLog, AuditLog>();

        services.AddScoped<IRegistrationService, RegistrationService>();
        services.AddScoped<ILoginService, LoginService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<IAccessTokenService, AccessTokenService>();
        services.AddScoped<IUserDirectory, UserDirectory>();
        services.AddScoped<IUserAdministration, UserAdministration>();
        services.AddSingleton<IEmailSender, LoggingEmailSender>();

        services.AddSingleton<IFileStorage, LocalFileStorage>();

        // Models are loaded once per file; a PredictionEngine is created per call because it is not thread-safe.
        services.AddSingleton<ISceneHoursPredictor, MlSceneHoursPredictor>();

        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("database");

        return services;
    }
}
