using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SongClue.Core.Data;

namespace SongClue.Web.Infrastructure;

/// <summary>
/// Confirms the database is actually reachable. Since every host action is a write and the
/// database is the only source of truth, "can I reach Postgres" is the same question as
/// "can this app run a game right now".
/// </summary>
public sealed class DatabaseHealthCheck(IDbContextFactory<SongClueDbContext> factory)
    : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await factory.CreateDbContextAsync(cancellationToken);

            return await db.Database.CanConnectAsync(cancellationToken)
                ? HealthCheckResult.Healthy()
                : HealthCheckResult.Unhealthy("Database is not accepting connections.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database check failed.", ex);
        }
    }
}
