using Microsoft.EntityFrameworkCore;
using SongClue.Core.Data;
using SongClue.Core.Entities;

namespace SongClue.Web.Services;

/// <summary>
/// Loads a game's live state and moves it forward. Every mutation persists immediately and then
/// broadcasts, so no game state ever lives only in a Blazor circuit.
/// </summary>
public sealed class GameSessionService(
    IDbContextFactory<SongClueDbContext> factory,
    GameBroadcaster broadcaster)
{
    /// <summary>
    /// Loads the whole night in one graph: rounds, questions, answer parts, bonuses, teams and
    /// their responses. Deliberately eager — the host console needs all of it to show running
    /// totals, and one round trip beats twenty during a live game.
    /// </summary>
    public async Task<Game?> LoadAsync(Guid gameId, CancellationToken ct = default)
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
            .Include(g => g.GameTeams.OrderBy(gt => gt.RegistrationOrder))
                .ThenInclude(gt => gt.Team)
            .Include(g => g.GameTeams)
                .ThenInclude(gt => gt.Responses)
                    .ThenInclude(r => r.ResponseParts)
            .FirstOrDefaultAsync(g => g.Id == gameId, ct);
    }

    public async Task<Game?> FindByDisplayTokenAsync(string token, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var id = await db.Games
            .AsNoTracking()
            .Where(g => g.DisplayToken == token)
            .Select(g => (Guid?)g.Id)
            .FirstOrDefaultAsync(ct);

        return id is null ? null : await LoadAsync(id.Value, ct);
    }

    /// <summary>Games the host can pick from, newest first.</summary>
    public async Task<List<Game>> ListRecentAsync(int take = 25, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        return await db.Games
            .AsNoTracking()
            .Include(g => g.Season)
                .ThenInclude(s => s!.Venue)
            .Include(g => g.GameTeams)
            .OrderByDescending(g => g.ScheduledFor)
            .Take(take)
            .ToListAsync(ct);
    }

    /// <summary>Moves the display to a specific question and shows its card.</summary>
    public Task GoToQuestionAsync(Guid gameId, Guid questionId, CancellationToken ct = default) =>
        MutateAsync(gameId, GameChangeKind.Presentation, game =>
        {
            game.CurrentQuestionId = questionId;
            game.DisplayScene = DisplayScene.QuestionCard;

            if (game.Status == GameStatus.Setup || game.Status == GameStatus.Draft)
            {
                game.Status = GameStatus.Live;
                game.StartedAtUtc ??= DateTimeOffset.UtcNow;
            }
        }, ct);

    public Task SetSceneAsync(Guid gameId, DisplayScene scene, CancellationToken ct = default) =>
        MutateAsync(gameId, GameChangeKind.Presentation, game => game.DisplayScene = scene, ct);

    /// <summary>Opens registration. Does not begin the question sequence.</summary>
    public Task OpenForRegistrationAsync(Guid gameId, CancellationToken ct = default) =>
        MutateAsync(gameId, GameChangeKind.Status, game =>
        {
            game.Status = GameStatus.Setup;
            game.DisplayScene = DisplayScene.Welcome;
        }, ct);

    /// <summary>
    /// Ends the night. This is also the point at which results become publicly visible — while
    /// a game is Live its scores stay off the public pages, so nobody is tempted to follow along
    /// on their phone instead of playing.
    /// </summary>
    public Task CompleteAsync(Guid gameId, CancellationToken ct = default) =>
        MutateAsync(gameId, GameChangeKind.Status, game =>
        {
            game.Status = GameStatus.Complete;
            game.CompletedAtUtc = DateTimeOffset.UtcNow;
            game.DisplayScene = DisplayScene.FinalResults;
        }, ct);

    /// <summary>
    /// Moves a finished game back to Live and removes it from the public season page until
    /// completed again — the recovery path for an accidental finish or late score correction.
    /// </summary>
    public Task ReopenAsync(Guid gameId, CancellationToken ct = default) =>
        MutateAsync(gameId, GameChangeKind.Status, game =>
        {
            if (game.Status != GameStatus.Complete)
            {
                return;
            }

            game.Status = GameStatus.Live;
            game.CompletedAtUtc = null;
            game.DisplayScene = DisplayScene.Standings;
        }, ct);

    /// <summary>
    /// Applies a change to the game row, bumps its state version, and notifies listeners.
    /// The version bump is what lets a reconnecting display tell whether it missed anything.
    /// </summary>
    private async Task MutateAsync(
        Guid gameId,
        GameChangeKind kind,
        Action<Game> change,
        CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var game = await db.Games.FirstOrDefaultAsync(g => g.Id == gameId, ct)
            ?? throw new InvalidOperationException($"Game {gameId} was not found.");

        change(game);
        game.StateVersion++;

        await db.SaveChangesAsync(ct);

        await broadcaster.PublishAsync(new GameChanged(gameId, kind, game.StateVersion));
    }

    /// <summary>
    /// Bumps the version and notifies, for callers that changed related rows rather than the
    /// game row itself (registration, scoring).
    /// </summary>
    internal async Task TouchAsync(Guid gameId, GameChangeKind kind, CancellationToken ct = default) =>
        await MutateAsync(gameId, kind, _ => { }, ct);
}
