using Microsoft.EntityFrameworkCore;
using SongClue.Core.Data;
using SongClue.Core.Entities;
using SongClue.Core.Scoring;

namespace SongClue.Web.Services;

/// <summary>What the host marked on one sheet.</summary>
public sealed record ScoreInput
{
    public bool GotArtist { get; init; }

    public bool GotTitle { get; init; }

    /// <summary>Used only for questions without answer parts.</summary>
    public int AnswerPointsAwarded { get; init; }

    /// <summary>Ids of the answer parts this team got. Ignored when the question has none.</summary>
    public IReadOnlyCollection<Guid> CorrectAnswerPartIds { get; init; } = [];

    public int BonusPointsAwarded { get; init; }

    public bool NotSubmitted { get; init; }
}

/// <param name="SuggestedFirstCorrectGameTeamId">
/// Who the app thinks earned the first-all-correct bonus. Offered for confirmation rather than
/// applied, because the host scores from a physical stack and may score out of order.
/// </param>
public sealed record ScoreResult(
    int PointsAwarded,
    bool IsAllCorrect,
    Guid? SuggestedFirstCorrectGameTeamId,
    bool BonusAlreadyAwarded);

/// <summary>
/// Writes and revises scores. Every method commits before returning — nothing is buffered in the
/// UI, so a dropped connection mid-stack never costs a tap that already happened.
/// </summary>
public sealed class ScoringService(
    IDbContextFactory<SongClueDbContext> factory,
    GameSessionService session)
{
    /// <summary>
    /// Records or revises one team's answer to one question.
    /// </summary>
    /// <remarks>
    /// <see cref="Response.ScoredSequence"/> is assigned as max + 1 without a transaction. A
    /// single host tapping through a stack cannot race himself, and if two devices ever did
    /// collide the sequence index is intentionally non-unique so the tap still succeeds —
    /// ordering then falls back to <see cref="Response.ScoredAtUtc"/>. Failing a tap mid-game to
    /// protect a tiebreak would be the wrong trade.
    /// </remarks>
    public async Task<ScoreResult> ScoreAsync(
        Guid questionId,
        Guid gameTeamId,
        ScoreInput input,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        await using var db = await factory.CreateDbContextAsync(ct);

        var question = await db.Questions
            .Include(q => q.AnswerParts)
            .Include(q => q.BonusAnswers)
            .Include(q => q.Responses)
                .ThenInclude(r => r.ResponseParts)
            .FirstOrDefaultAsync(q => q.Id == questionId, ct)
            ?? throw new InvalidOperationException($"Question {questionId} was not found.");

        var response = question.Responses.FirstOrDefault(r => r.GameTeamId == gameTeamId);

        if (response is null)
        {
            response = new Response
            {
                QuestionId = questionId,
                GameTeamId = gameTeamId,
                ScoredSequence = ScoreRules.NextScoredSequence(question.Responses),
            };

            question.Responses.Add(response);
            db.Responses.Add(response);
        }

        Apply(db, question, response, input);

        response.ScoredAtUtc = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(ct);

        var gameId = await GameIdForAsync(db, gameTeamId, ct);
        await session.TouchAsync(gameId, GameChangeKind.Scores, ct);

        var suggested = ScoreRules.SuggestFirstCorrect(question, question.Responses);
        var alreadyAwarded = question.Responses.Any(r => r.IsFirstCorrect);

        return new ScoreResult(
            ScoreRules.TotalFor(question, response),
            ScoreRules.IsAllCorrect(question, response),
            suggested,
            alreadyAwarded);
    }

    private static void Apply(SongClueDbContext db, Question question, Response response, ScoreInput input)
    {
        response.NotSubmitted = input.NotSubmitted;

        if (input.NotSubmitted)
        {
            // Keep the row so the team is visibly accounted for, but strip any marks so the
            // scoring rules can't award points for a sheet that never arrived.
            response.GotArtist = false;
            response.GotTitle = false;
            response.AnswerPointsAwarded = 0;
            response.BonusPointsAwarded = 0;
            response.IsFirstCorrect = false;
            if (response.ResponseParts.Count > 0)
            {
                db.ResponseParts.RemoveRange(response.ResponseParts);
                response.ResponseParts.Clear();
            }

            return;
        }

        response.GotArtist = input.GotArtist;
        response.GotTitle = input.GotTitle;
        response.BonusPointsAwarded = Math.Clamp(
            input.BonusPointsAwarded,
            0,
            ScoreRules.MaxBonusPoints(question));

        if (question.ScoringMode == ScoringMode.DirectTotal || question.AnswerParts.Count == 0)
        {
            response.AnswerPointsAwarded = Math.Clamp(
                input.AnswerPointsAwarded,
                0,
                question.AnswerPoints);
            if (response.ResponseParts.Count > 0)
            {
                db.ResponseParts.RemoveRange(response.ResponseParts);
                response.ResponseParts.Clear();
            }
        }
        else
        {
            SyncAnswerParts(db, question, response, input.CorrectAnswerPartIds);

            // Kept in step so the stored column stays meaningful if parts are removed later.
            response.AnswerPointsAwarded = ScoreRules.AnswerPointsFor(question, response);
        }

        // Lowering a score disqualifies the team from the first-all-correct bonus, so clear a
        // previously awarded flag immediately instead of leaving a phantom +1 behind.
        if (response.IsFirstCorrect && !ScoreRules.IsAllCorrect(question, response))
        {
            response.IsFirstCorrect = false;
        }
    }

    /// <summary>
    /// Reconciles the marked parts against what was previously stored, editing rather than
    /// replacing so revising a sheet doesn't churn rows.
    /// </summary>
    private static void SyncAnswerParts(
        SongClueDbContext db,
        Question question,
        Response response,
        IReadOnlyCollection<Guid> correctPartIds)
    {
        var valid = question.AnswerParts.Select(p => p.Id).ToHashSet();
        var wanted = correctPartIds.Where(valid.Contains).ToHashSet();

        foreach (var existing in response.ResponseParts.ToList())
        {
            if (!valid.Contains(existing.AnswerPartId))
            {
                db.ResponseParts.Remove(existing);
                response.ResponseParts.Remove(existing);

                continue;
            }

            existing.IsCorrect = wanted.Contains(existing.AnswerPartId);
        }

        var already = response.ResponseParts.Select(rp => rp.AnswerPartId).ToHashSet();

        foreach (var partId in wanted.Where(id => !already.Contains(id)))
        {
            var part = new ResponsePart
            {
                ResponseId = response.Id,
                AnswerPartId = partId,
                IsCorrect = true,
            };

            response.ResponseParts.Add(part);
            db.ResponseParts.Add(part);
        }
    }

    /// <summary>Full marks in one tap — the common case, and the one that has to be fastest.</summary>
    public async Task<ScoreResult> ScoreAllCorrectAsync(
        Guid questionId,
        Guid gameTeamId,
        CancellationToken ct = default)
    {
        ScoreInput input;

        await using (var db = await factory.CreateDbContextAsync(ct))
        {
            var question = await db.Questions
                .AsNoTracking()
                .Include(q => q.AnswerParts)
                .FirstOrDefaultAsync(q => q.Id == questionId, ct)
                ?? throw new InvalidOperationException($"Question {questionId} was not found.");

            var existingBonus = await db.Responses
                .AsNoTracking()
                .Where(r => r.QuestionId == questionId && r.GameTeamId == gameTeamId)
                .Select(r => (int?)r.BonusPointsAwarded)
                .FirstOrDefaultAsync(ct) ?? 0;

            input = question.ScoringMode == ScoringMode.DirectTotal
                ? new ScoreInput
                {
                    GotArtist = false,
                    GotTitle = false,
                    AnswerPointsAwarded = question.AnswerPoints,
                    CorrectAnswerPartIds = [],
                    BonusPointsAwarded = existingBonus,
                }
                : new ScoreInput
                {
                    GotArtist = question.ArtistPoints > 0,
                    GotTitle = question.TitlePoints > 0,
                    AnswerPointsAwarded = question.AnswerPoints,
                    CorrectAnswerPartIds = question.AnswerParts.Select(p => p.Id).ToList(),
                    BonusPointsAwarded = existingBonus,
                };
        }

        return await ScoreAsync(questionId, gameTeamId, input, ct);
    }

    /// <summary>Nothing right, but the sheet was turned in.</summary>
    public Task<ScoreResult> ScoreNothingAsync(
        Guid questionId,
        Guid gameTeamId,
        CancellationToken ct = default) =>
        ScoreAsync(questionId, gameTeamId, new ScoreInput(), ct);

    public Task<ScoreResult> MarkNotSubmittedAsync(
        Guid questionId,
        Guid gameTeamId,
        CancellationToken ct = default) =>
        ScoreAsync(questionId, gameTeamId, new ScoreInput { NotSubmitted = true }, ct);

    /// <summary>
    /// Gives the first-all-correct bonus to one team, taking it off anyone who had it. Exclusive
    /// by construction, so a mis-tap can't award it twice.
    /// </summary>
    public async Task AwardFirstCorrectAsync(
        Guid questionId,
        Guid gameTeamId,
        CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var responses = await db.Responses
            .Where(r => r.QuestionId == questionId)
            .ToListAsync(ct);

        foreach (var response in responses)
        {
            response.IsFirstCorrect = response.GameTeamId == gameTeamId;
        }

        await db.SaveChangesAsync(ct);

        var gameId = await GameIdForAsync(db, gameTeamId, ct);
        await session.TouchAsync(gameId, GameChangeKind.Scores, ct);
    }

    /// <summary>Takes the first-correct bonus off every team on this question.</summary>
    public async Task ClearFirstCorrectAsync(Guid questionId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var responses = await db.Responses
            .Where(r => r.QuestionId == questionId && r.IsFirstCorrect)
            .ToListAsync(ct);

        if (responses.Count == 0)
        {
            return;
        }

        foreach (var response in responses)
        {
            response.IsFirstCorrect = false;
        }

        await db.SaveChangesAsync(ct);

        var gameId = await GameIdForAsync(db, responses[0].GameTeamId, ct);
        await session.TouchAsync(gameId, GameChangeKind.Scores, ct);
    }

    /// <summary>
    /// Discards a team's score for a question, returning it to unscored. The sequence number is
    /// not reused, so undoing does not let a later sheet jump the first-correct queue.
    /// </summary>
    public async Task<bool> UndoAsync(
        Guid questionId,
        Guid gameTeamId,
        CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);

        var response = await db.Responses
            .Include(r => r.ResponseParts)
            .FirstOrDefaultAsync(r => r.QuestionId == questionId && r.GameTeamId == gameTeamId, ct);

        if (response is null)
        {
            return false;
        }

        db.Responses.Remove(response);

        await db.SaveChangesAsync(ct);

        var gameId = await GameIdForAsync(db, gameTeamId, ct);
        await session.TouchAsync(gameId, GameChangeKind.Scores, ct);

        return true;
    }

    private static async Task<Guid> GameIdForAsync(
        SongClueDbContext db,
        Guid gameTeamId,
        CancellationToken ct) =>
        await db.GameTeams
            .AsNoTracking()
            .Where(gt => gt.Id == gameTeamId)
            .Select(gt => gt.GameId)
            .FirstAsync(ct);
}
