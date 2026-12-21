using GreensLocalPartyWebsite.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace GreensLocalPartyWebsite.Services;

public sealed class DatabaseHealthCheck(IServiceScopeFactory scopeFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<LocalPartyDbContext>();

            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy("The application database is reachable.")
                : HealthCheckResult.Unhealthy("The application database is not reachable.");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("The application database health check failed.", exception);
        }
    }
}
