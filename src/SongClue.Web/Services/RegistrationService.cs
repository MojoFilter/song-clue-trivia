using Microsoft.EntityFrameworkCore;
using SongClue.Core.Data;
using SongClue.Core.Entities;
using SongClue.Core.Teams;

namespace SongClue.Web.Services;

/// <param name="AlreadyRegistered">True when this team is already playing tonight.</param>
public sealed record TeamSuggestion(
    Guid TeamId,
    string Name,
    TeamMatchKind Kind,
    bool AlreadyRegistered);

public enum RegistrationOutcome
{
    Registered,

    /// <summary>Already playing tonight. Not an error — the host tapped twice.</summary>
    AlreadyPlaying,

    /// <summary>Nothing usable was typed.</summary>
    NameRequired,
}

public sealed record RegistrationResult(RegistrationOutcome Outcome, GameTeam? GameTeam, string? Message);

/// <summary>
/// Team registration, built around the fact that the host does this under pressure with a queue
/// of people in front of him. The whole design target is three seconds per team.
/// </summary>
public sealed class RegistrationService(
    IDbContextFactory<SongClueDbContext> factory,
    GameSessionService session,
    ILogger<RegistrationService> logger)
{
    /// <summary>
    /// Type-ahead over every team in the season, so a returning team is one tap rather than a
    /// re-type. Teams already registered tonight are flagged rather than hidden — seeing
    /// "already playing" is more useful than the name silently vanishing.
    /// </summary>
    public async Task<List<TeamSuggestion>> SuggestAsync(
        Guid gameId,
        string? partial,
        int limit = 6,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(partial))
        {
            return [];
        }

        await using var db = await factory.CreateDbContextAsync(ct);

        var game = await db.Games
            .AsNoTracking()
            .Where(g => g.Id == gameId)
            .Select(g => new { g.SeasonId })
            .FirstOrDefaultAsync(ct);

        if (game is null)
        {
            return [];
        }

        var seasonTeams = await db.Teams
            .AsNoTracking()
            .Where(t => t.SeasonId == game.SeasonId)
            .Select(t => new { t.Id, t.Name })
            .ToListAsync(ct);

        var registeredTeamIds = await db.GameTeams
            .AsNoTracking()
            .Where(gt => gt.GameId == gameId)
            .Select(gt => gt.TeamId)
            .ToListAsync(ct);

        var registered = registeredTeamIds.ToHashSet();

        // Rank on the names, then map back to ids. Ranking happens in memory because the fuzzy
        // matching has no SQL equivalent; a season's team list is small enough that this is free.
        var byName = seasonTeams
            .GroupBy(t => t.Name)
            .ToDictionary(g => g.Key, g => g.First().Id);

        return TeamNaming.RankMatches(partial, byName.Keys, limit)
            .Select(match => new TeamSuggestion(
                byName[match.Name],
                match.Name,
                match.Kind,
                registered.Contains(byName[match.Name])))
            .ToList();
    }

    /// <summary>
    /// Registers a team by name, reusing the season's existing team when the name matches so
    /// accumulated season points follow them rather than splitting across two rows.
    /// </summary>
    public async Task<RegistrationResult> RegisterAsync(
        Guid gameId,
        string name,
        int playerCount = 1,
        CancellationToken ct = default)
    {
        var normalized = TeamNaming.Normalize(name);

        if (normalized.Length == 0)
        {
            return new RegistrationResult(RegistrationOutcome.NameRequired, null, "Enter a team name.");
        }

        await using var db = await factory.CreateDbContextAsync(ct);

        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == gameId, ct)
            ?? throw new InvalidOperationException($"Game {gameId} was not found.");

        var team = await db.Teams
            .FirstOrDefaultAsync(t => t.SeasonId == game.SeasonId && t.NormalizedName == normalized, ct);

        if (team is null)
        {
            team = new Team
            {
                SeasonId = game.SeasonId,
                Name = name.Trim(),
                NormalizedName = normalized,
            };

            db.Teams.Add(team);
        }

        var existing = await db.GameTeams
            .Include(gt => gt.Team)
            .FirstOrDefaultAsync(gt => gt.GameId == gameId && gt.TeamId == team.Id, ct);

        if (existing is not null)
        {
            return new RegistrationResult(
                RegistrationOutcome.AlreadyPlaying,
                existing,
                $"{existing.Team?.Name} is already playing tonight.");
        }

        var nextOrder = await db.GameTeams
            .Where(gt => gt.GameId == gameId)
            .Select(gt => (int?)gt.RegistrationOrder)
            .MaxAsync(ct) ?? 0;

        var gameTeam = new GameTeam
        {
            GameId = gameId,
            TeamId = team.Id,
            Team = team,
            PlayerCount = Math.Max(1, playerCount),
            JoinedAtUtc = DateTimeOffset.UtcNow,
            RegistrationOrder = nextOrder + 1,
        };

        db.GameTeams.Add(gameTeam);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            // Two devices registering the same team at once, or a double-tap that raced the
            // lookup above. The unique indexes caught it; treat it as already playing.
            logger.LogInformation(ex, "Registration for {Name} collided; treating as already playing.", name);

            return new RegistrationResult(
                RegistrationOutcome.AlreadyPlaying,
                null,
                $"{name.Trim()} is already playing tonight.");
        }

        await session.TouchAsync(gameId, GameChangeKind.Teams, ct);

        return new RegistrationResult(RegistrationOutcome.Registered, gameTeam, null);
    }

    /// <summary>Registers an existing season team directly, skipping the name lookup.</summary>
    public async Task<RegistrationResult> RegisterExistingAsync(
        Guid gameId,
        Guid teamId,
        int playerCount = 1,
        CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var name = await db.Teams
            .Where(t => t.Id == teamId)
            .Select(t => t.Name)
            .FirstOrDefaultAsync(ct)
            ?? throw new InvalidOperationException($"Team {teamId} was not found.");

        return await RegisterAsync(gameId, name, playerCount, ct);
    }

    public async Task SetPlayerCountAsync(Guid gameTeamId, int playerCount, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var gameTeam = await db.GameTeams.FirstOrDefaultAsync(gt => gt.Id == gameTeamId, ct);

        if (gameTeam is null)
        {
            return;
        }

        gameTeam.PlayerCount = Math.Clamp(playerCount, 1, 99);

        await db.SaveChangesAsync(ct);
        await session.TouchAsync(gameTeam.GameId, GameChangeKind.Teams, ct);
    }

    /// <summary>
    /// Renames a team. Applies to the season identity, so it also fixes a typo on the
    /// leaderboard rather than just tonight's board.
    /// </summary>
    public async Task<bool> RenameAsync(Guid teamId, string newName, CancellationToken ct = default)
    {
        var normalized = TeamNaming.Normalize(newName);

        if (normalized.Length == 0)
        {
            return false;
        }

        await using var db = await factory.CreateDbContextAsync(ct);

        var team = await db.Teams.FirstOrDefaultAsync(t => t.Id == teamId, ct);

        if (team is null)
        {
            return false;
        }

        var clash = await db.Teams.AnyAsync(
            t => t.SeasonId == team.SeasonId && t.NormalizedName == normalized && t.Id != teamId,
            ct);

        if (clash)
        {
            return false;
        }

        team.Name = newName.Trim();
        team.NormalizedName = normalized;

        await db.SaveChangesAsync(ct);

        var gameIds = await db.GameTeams
            .AsNoTracking()
            .Where(gt => gt.TeamId == teamId)
            .Select(gt => gt.GameId)
            .Distinct()
            .ToListAsync(ct);

        foreach (var gameId in gameIds)
        {
            await session.TouchAsync(gameId, GameChangeKind.Teams, ct);
        }

        return true;
    }

    /// <summary>
    /// Removes a team from tonight. Refuses once the team has been scored, because silently
    /// deleting scored responses mid-game would be unrecoverable.
    /// </summary>
    public async Task<bool> UnregisterAsync(Guid gameTeamId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var gameTeam = await db.GameTeams
            .Include(gt => gt.Responses)
            .FirstOrDefaultAsync(gt => gt.Id == gameTeamId, ct);

        if (gameTeam is null || gameTeam.Responses.Count > 0)
        {
            return false;
        }

        var gameId = gameTeam.GameId;

        db.GameTeams.Remove(gameTeam);

        await db.SaveChangesAsync(ct);
        await session.TouchAsync(gameId, GameChangeKind.Teams, ct);

        return true;
    }
}
