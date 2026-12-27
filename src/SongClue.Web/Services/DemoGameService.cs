using Microsoft.EntityFrameworkCore;
using SongClue.Core.Data;
using SongClue.Core.Entities;
using SongClue.Core.Seeding;

namespace SongClue.Web.Services;

/// <summary>
/// Creates throwaway practice games. Distinct from authoring so a rehearsal is one tap and
/// carries no risk of being mistaken for a real night.
/// </summary>
public sealed class DemoGameService(IDbContextFactory<SongClueDbContext> factory)
{
    /// <summary>Seeds a fully authored demo game with a full roster and returns its id.</summary>
    public async Task<Guid> CreateAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        // Reuse the practice venue rather than adding an identical one on every run.
        var venue = await db.Venues
            .FirstOrDefaultAsync(v => v.Name == DemoContent.DemoVenueName, ct);

        var season = DemoContent.CreateDemoSeason(DateTimeOffset.UtcNow, venue, Random.Shared);

        db.Seasons.Add(season);

        await db.SaveChangesAsync(ct);

        return season.Games.Single().Id;
    }

    /// <summary>
    /// Removes every demo season and its games. Safe to run at any time — real seasons are
    /// untouched, since a demo game can only exist inside a demo season.
    /// </summary>
    public async Task<int> ClearAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var demoSeasonIds = await db.Games
            .Where(g => g.IsDemo)
            .Select(g => g.SeasonId)
            .Distinct()
            .ToListAsync(ct);

        if (demoSeasonIds.Count == 0)
        {
            return 0;
        }

        // Game.CurrentQuestionId -> Question is NoAction, so clear the pointer before removing
        // games/seasons (which cascade to questions).
        var demoGames = await db.Games
            .Where(g => demoSeasonIds.Contains(g.SeasonId) && g.CurrentQuestionId != null)
            .ToListAsync(ct);

        if (demoGames.Count > 0)
        {
            foreach (var game in demoGames)
            {
                game.CurrentQuestionId = null;
            }

            await db.SaveChangesAsync(ct);
        }

        // Response -> GameTeam is NoAction, so responses must go before registrations.
        // ResponseParts cascade from Response.
        var responses = await db.Responses
            .Where(r => demoSeasonIds.Contains(r.GameTeam!.Game!.SeasonId))
            .ToListAsync(ct);

        if (responses.Count > 0)
        {
            db.Responses.RemoveRange(responses);
            await db.SaveChangesAsync(ct);
        }

        // GameTeam -> Team is Restrict, so tonight's registrations have to go before the teams
        // they point at. Everything else cascades from the season.
        var gameTeams = await db.GameTeams
            .Where(gt => demoSeasonIds.Contains(gt.Game!.SeasonId))
            .ToListAsync(ct);

        db.GameTeams.RemoveRange(gameTeams);

        await db.SaveChangesAsync(ct);

        var seasons = await db.Seasons
            .Where(s => demoSeasonIds.Contains(s.Id))
            .ToListAsync(ct);

        db.Seasons.RemoveRange(seasons);

        await db.SaveChangesAsync(ct);

        await RemoveOrphanedDemoVenueAsync(db, ct);

        return seasons.Count;
    }

    /// <summary>
    /// Drops the practice venue once nothing points at it, so clearing practice games leaves the
    /// host's venue list as it was. Skipped if he has attached a real game to it.
    /// </summary>
    private static async Task RemoveOrphanedDemoVenueAsync(
        SongClueDbContext db,
        CancellationToken ct)
    {
        var venues = await db.Venues
            .Where(v => v.Name == DemoContent.DemoVenueName)
            .ToListAsync(ct);

        foreach (var venue in venues)
        {
            if (!await db.Seasons.AnyAsync(s => s.VenueId == venue.Id, ct))
            {
                db.Venues.Remove(venue);
            }
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> AnyDemoGamesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        return await db.Games.AnyAsync(g => g.IsDemo, ct);
    }
}
