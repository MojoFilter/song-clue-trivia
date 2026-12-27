using SongClue.Core.Entities;

namespace SongClue.Core.Scoring;

/// <summary>
/// The rules of the game, as pure functions over a question and a team's response.
/// No database, no clock, no state — so every rule below is directly unit-testable.
/// </summary>
public static class ScoreRules
{
    private static bool UsesPartScoring(Question question) =>
        question.ScoringMode == ScoringMode.Components && question.AnswerParts.Count > 0;

    /// <summary>
    /// Maximum answer credit. Under <see cref="ScoringMode.Components"/>, when a question defines
    /// answer parts their point total is authoritative and <see cref="Question.AnswerPoints"/> is
    /// ignored; this is what makes an authoring mismatch between the two impossible. Under
    /// <see cref="ScoringMode.DirectTotal"/>, <see cref="Question.AnswerPoints"/> is always
    /// authoritative even when <see cref="Question.AnswerParts"/> exist for display.
    /// </summary>
    public static int MaxAnswerPoints(Question question)
    {
        ArgumentNullException.ThrowIfNull(question);

        return UsesPartScoring(question)
            ? question.AnswerParts.Sum(p => p.Points)
            : question.AnswerPoints;
    }

    /// <summary>
    /// The headline value of a question: artist + title + answer. Excludes the first-correct
    /// bonus and any ad-hoc bonus answers, both of which are extra credit on top.
    /// </summary>
    public static int MaxPoints(Question question)
    {
        ArgumentNullException.ThrowIfNull(question);

        return question.ArtistPoints + question.TitlePoints + MaxAnswerPoints(question);
    }

    /// <summary>Total extra credit available from ad-hoc bonus answers.</summary>
    public static int MaxBonusPoints(Question question)
    {
        ArgumentNullException.ThrowIfNull(question);

        return question.BonusAnswers.Sum(b => b.Points);
    }

    /// <summary>
    /// Answer credit actually earned. Derived from the marked parts under
    /// <see cref="ScoringMode.Components"/> when the question has them; otherwise (including all
    /// <see cref="ScoringMode.DirectTotal"/> questions) the directly awarded value. Never exceeds
    /// the question's maximum.
    /// </summary>
    public static int AnswerPointsFor(Question question, Response response)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(response);

        if (response.NotSubmitted)
        {
            return 0;
        }

        var earned = UsesPartScoring(question)
            ? SumCorrectParts(question, response)
            : response.AnswerPointsAwarded;

        return Math.Clamp(earned, 0, MaxAnswerPoints(question));
    }

    private static int SumCorrectParts(Question question, Response response)
    {
        // Index the question's parts so an orphaned ResponsePart — one pointing at a part
        // that was edited away after scoring — contributes nothing rather than throwing.
        var pointsByPartId = question.AnswerParts.ToDictionary(p => p.Id, p => p.Points);

        return response.ResponseParts
            .Where(rp => rp.IsCorrect && pointsByPartId.ContainsKey(rp.AnswerPartId))
            .Sum(rp => pointsByPartId[rp.AnswerPartId]);
    }

    /// <summary>
    /// Whether this sheet was perfect: artist, title, and full answer credit. Ad-hoc bonus
    /// answers are deliberately excluded, so the host adding one mid-game never moves the
    /// goalposts for teams already scored.
    /// </summary>
    public static bool IsAllCorrect(Question question, Response response)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(response);

        if (response.NotSubmitted || MaxPoints(question) == 0)
        {
            return false;
        }

        // A component worth nothing can't be got wrong — this keeps questions where the host
        // chooses not to award the artist or title point from being unwinnable.
        var artistOk = question.ArtistPoints == 0 || response.GotArtist;
        var titleOk = question.TitlePoints == 0 || response.GotTitle;
        var answerOk = AnswerPointsFor(question, response) >= MaxAnswerPoints(question);

        return artistOk && titleOk && answerOk;
    }

    /// <summary>Everything this team earned on this question, bonuses included.</summary>
    public static int TotalFor(Question question, Response response)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(response);

        if (response.NotSubmitted)
        {
            return 0;
        }

        var total = AnswerPointsFor(question, response);

        if (response.GotArtist)
        {
            total += question.ArtistPoints;
        }

        if (response.GotTitle)
        {
            total += question.TitlePoints;
        }

        total += Math.Clamp(response.BonusPointsAwarded, 0, MaxBonusPoints(question));

        if (response.IsFirstCorrect && question.AllowsFirstCorrectBonus && IsAllCorrect(question, response))
        {
            total += question.FirstCorrectBonusPoints;
        }

        return total;
    }

    /// <summary>
    /// Which team the first-all-correct bonus should go to, based on the order the host
    /// scored the stack of sheets. The host console offers this as a one-tap confirmation
    /// rather than applying it silently, because he may score out of order and knows the
    /// real order the sheets came up.
    /// </summary>
    /// <returns>The winning <c>GameTeamId</c>, or null if nobody was perfect.</returns>
    public static Guid? SuggestFirstCorrect(Question question, IEnumerable<Response> responses)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(responses);

        if (!question.AllowsFirstCorrectBonus)
        {
            return null;
        }

        return responses
            .Where(r => IsAllCorrect(question, r))
            .OrderBy(r => r.ScoredSequence)
            .ThenBy(r => r.ScoredAtUtc)
            .Select(r => (Guid?)r.GameTeamId)
            .FirstOrDefault();
    }

    /// <summary>
    /// The next value for <see cref="Response.ScoredSequence"/> on a question. Callers must
    /// invoke this inside the same transaction as the insert to keep the sequence gapless.
    /// </summary>
    public static int NextScoredSequence(IEnumerable<Response> existingResponses)
    {
        ArgumentNullException.ThrowIfNull(existingResponses);

        var highest = existingResponses.Select(r => r.ScoredSequence).DefaultIfEmpty(0).Max();

        return highest + 1;
    }
}
