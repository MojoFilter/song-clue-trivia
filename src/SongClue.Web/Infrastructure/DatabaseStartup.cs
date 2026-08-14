using Microsoft.EntityFrameworkCore;
using SongClue.Core.Data;

namespace SongClue.Web.Infrastructure;

public static class DatabaseStartup
{
    /// <summary>
    /// Applies pending migrations before the app accepts traffic.
    /// </summary>
    /// <remarks>
    /// Migrating on startup is the right trade for a single-host app: there is no ops person
    /// to run a deploy step, and serving a half-migrated schema during a game would be far
    /// worse than a few extra seconds of boot. It relies on there being exactly one instance,
    /// which is also what the in-process broadcaster assumes.
    /// </remarks>
    public static async Task ApplyMigrationsAsync(this WebApplication app)
    {
        var logger = app.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(DatabaseStartup));

        await using var context = await app.Services
            .GetRequiredService<IDbContextFactory<SongClueDbContext>>()
            .CreateDbContextAsync();

        var pending = (await context.Database.GetPendingMigrationsAsync()).ToList();

        if (pending.Count == 0)
        {
            logger.LogInformation("Database schema is up to date.");

            return;
        }

        logger.LogInformation(
            "Applying {Count} pending migration(s): {Migrations}",
            pending.Count,
            string.Join(", ", pending));

        await context.Database.MigrateAsync();

        logger.LogInformation("Database migrated.");
    }
}
