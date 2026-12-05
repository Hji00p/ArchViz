using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ArchViz.Infrastructure.Persistence;

/// <summary>Reports Unhealthy when PostgreSQL cannot be reached, for load balancers and monitoring.</summary>
public sealed class DatabaseHealthCheck(ArchVizDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        return await db.Database.CanConnectAsync(cancellationToken)
            ? HealthCheckResult.Healthy("PostgreSQL is reachable.")
            : HealthCheckResult.Unhealthy("PostgreSQL is not reachable.");
    }
}
