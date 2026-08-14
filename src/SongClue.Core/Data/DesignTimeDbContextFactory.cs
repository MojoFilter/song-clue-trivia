using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SongClue.Core.Data;

/// <summary>
/// Lets <c>dotnet ef migrations</c> build the model without booting the web app or standing up
/// Aspire. The connection string here is never used to connect — migrations are generated from
/// the model alone — but a syntactically valid one is required.
/// </summary>
/// <remarks>
/// Override with <c>SONGCLUE_MIGRATION_CONNECTION</c> when you genuinely want to run
/// <c>database update</c> against a real server from the CLI.
/// </remarks>
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<SongClueDbContext>
{
    private const string Fallback =
        "Host=localhost;Port=5432;Database=songclue;Username=postgres;Password=postgres";

    public SongClueDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("SONGCLUE_MIGRATION_CONNECTION") ?? Fallback;

        var options = new DbContextOptionsBuilder<SongClueDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new SongClueDbContext(options);
    }
}
