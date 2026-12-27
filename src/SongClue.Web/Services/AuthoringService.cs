using Microsoft.EntityFrameworkCore;
using SongClue.Core.Data;
using SongClue.Core.Entities;
using SongClue.Core.Games;

namespace SongClue.Web.Services;

/// <summary>
/// Everything the host does before a game night: setting up seasons and venues, scaffolding
/// games, and writing the questions.
/// </summary>
public sealed class AuthoringService(
    IDbContextFactory<SongClueDbContext> factory,
    GameSessionService session)
{
    // ---- Seasons

    public async Task<List<Season>> ListSeasonsAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        // Grouped by venue, because that is how the host thinks about them: several concurrent
        // seasons, one per pub.
        return await db.Seasons
            .AsNoTracking()
            .Include(s => s.Venue)
            .Include(s => s.Games)
            .OrderByDescending(s => s.IsActive)
            .ThenBy(s => s.Venue!.Name)
            .ThenByDescending(s => s.StartsOn)
            .ToListAsync(ct);
    }

    public async Task<Season?> GetSeasonAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        return await db.Seasons
            .AsNoTrackingWithIdentityResolution()
            .Include(s => s.Venue)
            .Include(s => s.Games.OrderByDescending(g => g.ScheduledFor))
                .ThenInclude(g => g.GameTeams)
            .Include(s => s.Teams)
            .FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    /// <summary>
    /// Creates a season at a venue. The venue is what separates one competition from another, so
    /// it is set here and every game in the season inherits it.
    /// </summary>
    public async Task<Guid> CreateSeasonAsync(
        string name,
        Guid? venueId,
        DateOnly startsOn,
        int gameCount,
        CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var venueName = venueId is null
            ? null
            : await db.Venues
                .Where(v => v.Id == venueId)
                .Select(v => v.Name)
                .FirstOrDefaultAsync(ct);

        var season = new Season
        {
            Name = name.Trim(),
            VenueId = venueId,
            Slug = await UniqueSlugAsync(db, venueName, name, ct),
            StartsOn = startsOn,
            GameCount = Math.Clamp(gameCount, 1, 52),
            IsActive = true,
        };

        db.Seasons.Add(season);

        await db.SaveChangesAsync(ct);

        return season.Id;
    }

    /// <summary>
    /// Builds the season's public URL slug from its venue and name.
    /// </summary>
    /// <remarks>
    /// The venue leads because concurrent seasons routinely share a name — a "Fall 2026" at three
    /// pubs would otherwise collide and end up as <c>fall-2026-2</c> and <c>-3</c>, which tells a
    /// player nothing about which board they are looking at. <c>marmadukes-fall-2026</c> does.
    /// A counter is still appended if even that repeats, so the unique index can never reject it.
    /// </remarks>
    private static async Task<string> UniqueSlugAsync(
        SongClueDbContext db,
        string? venueName,
        string seasonName,
        CancellationToken ct)
    {
        var baseSlug = Slugify($"{venueName} {seasonName}");

        if (baseSlug.Length == 0)
        {
            baseSlug = "season";
        }

        var slug = baseSlug;
        var suffix = 2;

        while (await db.Seasons.AnyAsync(s => s.Slug == slug, ct))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        return slug;
    }

    private static string Slugify(string value)
    {
        var chars = value
            .Trim()
            .ToLowerInvariant()
            .Select(ch => char.IsLetterOrDigit(ch) ? ch : '-')
            .ToArray();

        // Collapse the runs of dashes that punctuation and spaces leave behind.
        return string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
    }

    public async Task SetSeasonActiveAsync(Guid seasonId, bool isActive, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var season = await db.Seasons.FirstOrDefaultAsync(s => s.Id == seasonId, ct);

        if (season is null)
        {
            return;
        }

        season.IsActive = isActive;

        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateSeasonAsync(
        Guid seasonId,
        string name,
        int gameCount,
        string? prizeNotes,
        bool isActive,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        await using var db = await factory.CreateDbContextAsync(ct);

        var season = await db.Seasons.FirstOrDefaultAsync(s => s.Id == seasonId, ct);

        if (season is null)
        {
            return;
        }

        season.Name = name.Trim();
        season.GameCount = Math.Clamp(gameCount, 1, 52);
        season.PrizeNotes = Blank(prizeNotes);
        season.IsActive = isActive;

        await db.SaveChangesAsync(ct);
    }

    // ---- Venues

    public async Task<List<Venue>> ListVenuesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        return await db.Venues.AsNoTracking().OrderBy(v => v.Name).ToListAsync(ct);
    }

    public async Task<Guid> CreateVenueAsync(string name, string? city, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var venue = new Venue { Name = name.Trim(), City = city?.Trim() };

        db.Venues.Add(venue);

        await db.SaveChangesAsync(ct);

        return venue.Id;
    }

    public async Task UpdateVenueAsync(
        Guid venueId,
        string name,
        string? city,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return;
        }

        await using var db = await factory.CreateDbContextAsync(ct);

        var venue = await db.Venues.FirstOrDefaultAsync(v => v.Id == venueId, ct);

        if (venue is null)
        {
            return;
        }

        venue.Name = name.Trim();
        venue.City = Blank(city);

        await db.SaveChangesAsync(ct);
    }

    // ---- Teams

    /// <summary>
    /// Merges <paramref name="sourceTeamId"/> into <paramref name="targetTeamId"/> within the
    /// same season, moving game registrations so combined season points stay under one row.
    /// </summary>
    public async Task<(bool Ok, string? Error)> MergeTeamsAsync(
        Guid sourceTeamId,
        Guid targetTeamId,
        CancellationToken ct = default)
    {
        if (sourceTeamId == targetTeamId)
        {
            return (false, "Choose a different team to merge into.");
        }

        await using var db = await factory.CreateDbContextAsync(ct);

        var strategy = db.Database.CreateExecutionStrategy();
        List<Guid> affectedGameIds = [];
        (bool Ok, string? Error) result = (false, "Could not merge teams.");

        await strategy.ExecuteAsync(async () =>
        {
            affectedGameIds = [];
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var source = await db.Teams.FirstOrDefaultAsync(t => t.Id == sourceTeamId, ct);
            var target = await db.Teams.FirstOrDefaultAsync(t => t.Id == targetTeamId, ct);

            if (source is null || target is null)
            {
                result = (false, "One of those teams could not be found.");
                await tx.RollbackAsync(ct);
                return;
            }

            if (source.SeasonId != target.SeasonId)
            {
                result = (false, "Teams can only be merged within the same season.");
                await tx.RollbackAsync(ct);
                return;
            }

            var sourceRegs = await db.GameTeams
                .Include(gt => gt.Responses)
                .Where(gt => gt.TeamId == sourceTeamId)
                .ToListAsync(ct);

            var targetGameIds = (await db.GameTeams
                .AsNoTracking()
                .Where(gt => gt.TeamId == targetTeamId)
                .Select(gt => gt.GameId)
                .ToListAsync(ct)).ToHashSet();

            foreach (var reg in sourceRegs)
            {
                if (!targetGameIds.Contains(reg.GameId))
                {
                    reg.TeamId = targetTeamId;
                    affectedGameIds.Add(reg.GameId);
                    continue;
                }

                if (reg.Responses.Count > 0)
                {
                    result = (false, "Both teams have scored responses in the same game — undo one team's scores in that game first.");
                    await tx.RollbackAsync(ct);
                    return;
                }

                db.GameTeams.Remove(reg);
                affectedGameIds.Add(reg.GameId);
            }

            await db.SaveChangesAsync(ct);

            db.Teams.Remove(source);
            await db.SaveChangesAsync(ct);

            await tx.CommitAsync(ct);
            result = (true, null);
        });

        if (result.Ok)
        {
            foreach (var gameId in affectedGameIds.Distinct())
            {
                await session.TouchAsync(gameId, GameChangeKind.Teams, ct);
            }
        }

        return result;
    }

    // ---- Games

    /// <summary>
    /// Scaffolds a new night with the standard shape and the season's point defaults. The venue
    /// comes from the season, so there is nothing to choose here.
    /// </summary>
    public async Task<Guid> CreateGameAsync(
        Guid seasonId,
        DateTimeOffset scheduledFor,
        CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var season = await db.Seasons.FirstOrDefaultAsync(s => s.Id == seasonId, ct)
            ?? throw new InvalidOperationException($"Season {seasonId} was not found.");

        var game = GameBuilder.CreateGame(season, scheduledFor);

        db.Games.Add(game);

        await db.SaveChangesAsync(ct);

        return game.Id;
    }

    /// <summary>
    /// Non-demo games across all seasons and venues that can be cloned into a new night.
    /// </summary>
    public async Task<List<Game>> ListCloneableGamesAsync(int take = 30, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        return await db.Games
            .AsNoTracking()
            .Include(g => g.Season)
                .ThenInclude(s => s!.Venue)
            .Where(g => !g.IsDemo)
            .OrderByDescending(g => g.ScheduledFor)
            .Take(take)
            .ToListAsync(ct);
    }

    /// <summary>
    /// Copies a previous night's questions into a new one — supporting both same-season and
    /// cross-venue reuse when <paramref name="targetSeasonId"/> is supplied.
    /// </summary>
    public async Task<Guid> CloneGameAsync(
        Guid sourceGameId,
        DateTimeOffset scheduledFor,
        Guid? targetSeasonId = null,
        CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var source = await db.Games
            .AsNoTrackingWithIdentityResolution()
            .Include(g => g.Rounds)
                .ThenInclude(r => r.Questions)
                    .ThenInclude(q => q.AnswerParts)
            .Include(g => g.Rounds)
                .ThenInclude(r => r.Questions)
                    .ThenInclude(q => q.BonusAnswers)
            .FirstOrDefaultAsync(g => g.Id == sourceGameId, ct)
            ?? throw new InvalidOperationException($"Game {sourceGameId} was not found.");

        Season? targetSeason = null;

        if (targetSeasonId is { } seasonId)
        {
            targetSeason = await db.Seasons.FirstOrDefaultAsync(s => s.Id == seasonId, ct)
                ?? throw new InvalidOperationException($"Season {seasonId} was not found.");
        }

        var clone = GameBuilder.CloneForNewNight(source, scheduledFor, targetSeason);

        db.Games.Add(clone);

        await db.SaveChangesAsync(ct);

        return clone.Id;
    }

    public async Task UpdateGameAsync(
        Guid gameId,
        DateTimeOffset scheduledFor,
        CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == gameId, ct);

        if (game is null)
        {
            return;
        }

        game.ScheduledFor = scheduledFor;

        await db.SaveChangesAsync(ct);
        await session.TouchAsync(gameId, GameChangeKind.Status, ct);
    }

    /// <summary>
    /// Deletes a game. Refuses once anything has been scored: cascading away a night's results
    /// from a single tap is not a recoverable mistake.
    /// </summary>
    public async Task<bool> DeleteGameAsync(Guid gameId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var game = await db.Games
            .Include(g => g.GameTeams)
                .ThenInclude(gt => gt.Responses)
            .FirstOrDefaultAsync(g => g.Id == gameId, ct);

        if (game is null || game.GameTeams.Any(gt => gt.Responses.Count > 0))
        {
            return false;
        }

        // Game.CurrentQuestionId -> Question is NoAction, so clear it before cascading questions.
        if (game.CurrentQuestionId is not null)
        {
            game.CurrentQuestionId = null;
            await db.SaveChangesAsync(ct);
        }

        // GameTeam -> Team is Restrict, so registrations must go before the game cascade runs.
        db.GameTeams.RemoveRange(game.GameTeams);
        db.Games.Remove(game);

        await db.SaveChangesAsync(ct);

        return true;
    }

    // ---- Rounds and questions

    public async Task<Game?> GetGameForEditingAsync(Guid gameId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        return await db.Games
            .AsNoTrackingWithIdentityResolution()
            .Include(g => g.Season)
                .ThenInclude(s => s!.Venue)
            .Include(g => g.Rounds.OrderBy(r => r.Half).ThenBy(r => r.Ordinal))
                .ThenInclude(r => r.Questions.OrderBy(q => q.Ordinal))
                    .ThenInclude(q => q.AnswerParts.OrderBy(p => p.Ordinal))
            .Include(g => g.Rounds)
                .ThenInclude(r => r.Questions)
                    .ThenInclude(q => q.BonusAnswers)
            .FirstOrDefaultAsync(g => g.Id == gameId, ct);
    }

    public async Task SaveRoundAsync(
        Guid roundId,
        string theme,
        bool revealThemeUpFront,
        CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var round = await db.Rounds.FirstOrDefaultAsync(r => r.Id == roundId, ct);

        if (round is null)
        {
            return;
        }

        round.Theme = theme.Trim();
        round.RevealThemeUpFront = revealThemeUpFront;

        await db.SaveChangesAsync(ct);
        await session.TouchAsync(round.GameId, GameChangeKind.Presentation, ct);
    }

    /// <summary>Saves one question's content, scoring settings, and structured sub-questions/parts.</summary>
    public async Task SaveQuestionAsync(QuestionEdit edit, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(edit);

        await using var db = await factory.CreateDbContextAsync(ct);

        Guid? gameId = null;

        var strategy = db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            var question = await db.Questions
                .Include(q => q.Round)
                .Include(q => q.AnswerParts)
                .FirstOrDefaultAsync(q => q.Id == edit.QuestionId, ct);

            if (question is null)
            {
                await tx.RollbackAsync(ct);
                return;
            }

            gameId = question.Round!.GameId;

            question.Prompt = edit.Prompt.Trim();
            question.ArtistAnswer = Blank(edit.ArtistAnswer);
            question.TitleAnswer = Blank(edit.TitleAnswer);
            question.AnswerText = Blank(edit.AnswerText);
            question.HostNotes = Blank(edit.HostNotes);
            question.AllowsFirstCorrectBonus = edit.AllowsFirstCorrectBonus;
            question.FirstCorrectBonusPoints = Math.Clamp(edit.FirstCorrectBonusPoints, 0, 50);
            question.ScoringMode = edit.ScoringMode;

            if (edit.ScoringMode == ScoringMode.DirectTotal)
            {
                // One number is the whole question for scoring, while AnswerParts remain intact
                // for displaying individual sub-questions and answers.
                question.ArtistPoints = 0;
                question.TitlePoints = 0;
                question.AnswerPoints = Math.Clamp(edit.AnswerPoints, 0, 500);
            }
            else
            {
                question.ArtistPoints = Math.Clamp(edit.ArtistPoints, 0, 50);
                question.TitlePoints = Math.Clamp(edit.TitlePoints, 0, 50);
                question.AnswerPoints = Math.Clamp(edit.AnswerPoints, 0, 500);
            }

            await ReconcilePartsAsync(db, question, edit.AnswerParts, ct);

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });

        if (gameId is { } id)
        {
            await session.TouchAsync(id, GameChangeKind.Presentation, ct);
        }
    }

    private static async Task ReconcilePartsAsync(
        SongClueDbContext db,
        Question question,
        IReadOnlyList<AnswerPartEdit> incoming,
        CancellationToken ct)
    {
        var keptIds = incoming
            .Where(p => p.Id is not null)
            .Select(p => p.Id!.Value)
            .ToHashSet();

        var removed = question.AnswerParts
            .Where(p => !keptIds.Contains(p.Id))
            .ToList();

        if (removed.Count > 0)
        {
            await RemovePartsAsync(db, removed, ct);
            foreach (var part in removed)
            {
                question.AnswerParts.Remove(part);
            }
        }

        var existingById = question.AnswerParts.ToDictionary(p => p.Id);

        // Temporarily move surviving parts whose ordinal changes to unique negative values so
        // reordering or renumbering never collides on the unique (QuestionId, Ordinal) index.
        var needsShift = false;
        var tempOrdinal = -1;
        for (var i = 0; i < incoming.Count; i++)
        {
            if (incoming[i].Id is { } id && existingById.TryGetValue(id, out var part) && part.Ordinal != i + 1)
            {
                part.Ordinal = tempOrdinal--;
                needsShift = true;
            }
        }

        if (needsShift)
        {
            await db.SaveChangesAsync(ct);
        }

        for (var i = 0; i < incoming.Count; i++)
        {
            var item = incoming[i];
            var ordinal = i + 1;

            if (item.Id is { } id && existingById.TryGetValue(id, out var existing))
            {
                existing.Ordinal = ordinal;
                existing.Prompt = Blank(item.Prompt);
                existing.Text = item.Text.Trim();
                existing.Points = Math.Clamp(item.Points, 0, 100);
            }
            else
            {
                var created = new AnswerPart
                {
                    QuestionId = question.Id,
                    Ordinal = ordinal,
                    Prompt = Blank(item.Prompt),
                    Text = item.Text.Trim(),
                    Points = Math.Clamp(item.Points, 0, 100),
                };

                question.AnswerParts.Add(created);
                db.AnswerParts.Add(created);
            }
        }
    }

    private static string? Blank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// Deletes answer parts along with any marks teams have already made against them.
    /// </summary>
    /// <remarks>
    /// <c>ResponsePart -> AnswerPart</c> is deliberately NoAction, so the dependent rows have to
    /// go first or the delete fails on a foreign key. That path is reachable in normal use: the
    /// host reshapes the final and some sheets are already scored. A mark on a part that no longer
    /// exists is meaningless, and the scoring rules recompute from whatever parts remain.
    /// </remarks>
    private static async Task RemovePartsAsync(
        SongClueDbContext db,
        IReadOnlyCollection<AnswerPart> parts,
        CancellationToken ct)
    {
        if (parts.Count == 0)
        {
            return;
        }

        var partIds = parts.Select(p => p.Id).ToList();

        var orphanedMarks = await db.ResponseParts
            .Where(rp => partIds.Contains(rp.AnswerPartId))
            .ToListAsync(ct);

        db.ResponseParts.RemoveRange(orphanedMarks);
        db.AnswerParts.RemoveRange(parts);

        // Committed before renumbering so the unique (QuestionId, Ordinal) index is never
        // violated mid-update by a value still held by a row being removed.
        await db.SaveChangesAsync(ct);
    }

    public async Task AddBonusAnswerAsync(Guid questionId, string text, int points, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        db.BonusAnswers.Add(new BonusAnswer
        {
            QuestionId = questionId,
            Text = text.Trim(),
            Points = Math.Clamp(points, 0, 100),
        });

        await db.SaveChangesAsync(ct);

        var gameId = await db.Questions
            .AsNoTracking()
            .Where(q => q.Id == questionId)
            .Select(q => (Guid?)q.Round!.GameId)
            .FirstOrDefaultAsync(ct);

        if (gameId is { } id)
        {
            await session.TouchAsync(id, GameChangeKind.Presentation, ct);
        }
    }

    public async Task RemoveBonusAnswerAsync(Guid bonusAnswerId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var bonus = await db.BonusAnswers
            .Include(b => b.Question)
                .ThenInclude(q => q!.Round)
            .FirstOrDefaultAsync(b => b.Id == bonusAnswerId, ct);

        if (bonus is null)
        {
            return;
        }

        var gameId = bonus.Question!.Round!.GameId;

        db.BonusAnswers.Remove(bonus);

        await db.SaveChangesAsync(ct);
        await session.TouchAsync(gameId, GameChangeKind.Presentation, ct);
    }

    /// <summary>Moves a game out of Draft so it can take registrations.</summary>
    public async Task OpenForPlayAsync(Guid gameId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == gameId, ct);

        if (game is null || game.Status != GameStatus.Draft)
        {
            return;
        }

        game.Status = GameStatus.Setup;

        await db.SaveChangesAsync(ct);
        await session.TouchAsync(gameId, GameChangeKind.Status, ct);
    }
}

/// <param name="AnswerParts">Ordered part values to save; omitted existing parts are removed.</param>
public sealed record QuestionEdit(
    Guid QuestionId,
    string Prompt,
    string? ArtistAnswer,
    string? TitleAnswer,
    string? AnswerText,
    string? HostNotes,
    int ArtistPoints,
    int TitlePoints,
    int AnswerPoints,
    bool AllowsFirstCorrectBonus,
    int FirstCorrectBonusPoints,
    ScoringMode ScoringMode,
    IReadOnlyList<AnswerPartEdit> AnswerParts);

public sealed record AnswerPartEdit(Guid? Id, string? Prompt, string Text, int Points);
