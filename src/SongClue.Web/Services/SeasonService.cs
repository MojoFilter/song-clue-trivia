using Microsoft.EntityFrameworkCore;
using SongClue.Core.Data;
using SongClue.Core.Entities;
using SongClue.Core.Scoring;

namespace SongClue.Web.Services;

/// <param name="Standings">Season leaderboard, best first.</param>
/// <param name="LiveGameInProgress">
/// True when a game is running right now. Its scores are excluded — see <see cref="SeasonService"/>.
/// </param>
public sealed record SeasonPage(
    Season Season,
    List<TeamSeasonScore> Standings,
    List<Game> CompletedGames,
    List<Game> UpcomingGames,
    bool LiveGameInProgress);

/// <summary>
/// Read models for the public season page.
/// </summary>
public sealed class SeasonService(IDbContextFactory<SongClueDbContext> factory)
{
    /// <summary>
    /// Builds the public view of a season.
    /// </summary>
    /// <remarks>
    /// Only <see cref="GameStatus.Complete"/> games count. That is a product decision, not a
    /// technical one: publishing a running game's scores would invite everyone to follow along on
    /// their phones instead of playing. Demo games are excluded further down by
    /// <see cref="Standings.ToTeamGamePoints"/>.
    /// </remarks>
    public async Task<SeasonPage?> GetPublicPageAsync(string slug, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var season = await db.Seasons
            .AsNoTracking()
            .Include(s => s.Venue)
            .FirstOrDefaultAsync(s => s.Slug == slug, ct);

        if (season is null)
        {
            return null;
        }

        var completed = await LoadGamesAsync(db, season.Id, GameStatus.Complete, ct);

        var questionsById = completed
            .SelectMany(g => g.Rounds)
            .SelectMany(r => r.Questions)
            .ToDictionary(q => q.Id);

        var gamePoints = completed
            .SelectMany(game => Standings.ToTeamGamePoints(game, questionsById))
            .ToList();

        var upcoming = await db.Games
            .AsNoTracking()
            .Where(g => g.SeasonId == season.Id
                && !g.IsDemo
                && g.Status != GameStatus.Complete)
            .OrderBy(g => g.ScheduledFor)
            .ToListAsync(ct);

        return new SeasonPage(
            season,
            Standings.ForSeason(gamePoints),
            completed.OrderByDescending(g => g.ScheduledFor).ToList(),
            upcoming.Where(g => g.Status != GameStatus.Live).ToList(),
            upcoming.Any(g => g.Status == GameStatus.Live));
    }

    private static async Task<List<Game>> LoadGamesAsync(
        SongClueDbContext db,
        Guid seasonId,
        GameStatus status,
        CancellationToken ct) =>
        await db.Games
            .AsNoTrackingWithIdentityResolution()
            .Include(g => g.Rounds)
                .ThenInclude(r => r.Questions)
                    .ThenInclude(q => q.AnswerParts)
            .Include(g => g.Rounds)
                .ThenInclude(r => r.Questions)
                    .ThenInclude(q => q.BonusAnswers)
            .Include(g => g.GameTeams)
                .ThenInclude(gt => gt.Team)
            .Include(g => g.GameTeams)
                .ThenInclude(gt => gt.Responses)
                    .ThenInclude(r => r.ResponseParts)
            .Where(g => g.SeasonId == seasonId && !g.IsDemo && g.Status == status)
            .ToListAsync(ct);

    /// <summary>Seasons with a public page, newest first.</summary>
    public async Task<List<Season>> ListAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        return await db.Seasons
            .AsNoTracking()
            .OrderByDescending(s => s.IsActive)
            .ThenByDescending(s => s.StartsOn)
            .ToListAsync(ct);
    }
}
