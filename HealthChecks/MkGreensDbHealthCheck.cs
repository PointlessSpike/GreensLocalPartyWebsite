using Microsoft.Extensions.Diagnostics.HealthChecks;
using GreensLocalPartyWebsite.Data;

namespace GreensLocalPartyWebsite.HealthChecks;

public sealed class GreensDbHealthCheck(GreensLocalPartyWebsiteContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("The database is reachable.")
                : HealthCheckResult.Unhealthy("The database is not reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("The database health check failed.", ex);
        }
    }
}
