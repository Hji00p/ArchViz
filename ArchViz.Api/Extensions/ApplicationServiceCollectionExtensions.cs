using ArchViz.Application.Common;
using ArchViz.Application.Communication;
using ArchViz.Application.Orders;

namespace ArchViz.Api.Extensions;

public static class ApplicationServiceCollectionExtensions
{
    /// <summary>
    /// Registers every use-case handler of the Application project (classes whose name ends
    /// with "Handler") plus shared application services. A new handler needs no manual line here.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var handlerTypes = typeof(SubmitOrderHandler).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsPublic: true } &&
                           type.Name.EndsWith("Handler", StringComparison.Ordinal));

        foreach (var handlerType in handlerTypes)
        {
            services.AddScoped(handlerType);
        }

        services.AddScoped<SceneAccess>();
        services.AddScoped<ChatParticipants>();

        // One Notifier per request, shared by the handler that stages and publishes.
        services.AddScoped<Notifier>();

        return services;
    }
}
