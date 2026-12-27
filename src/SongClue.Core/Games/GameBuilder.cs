using SongClue.Core.Entities;

namespace SongClue.Core.Games;

/// <summary>
/// Creates the round and question skeleton for a new game, applying the season's point
/// defaults. Shared by the authoring UI and the demo seeder so both produce identical shapes.
/// </summary>
public static class GameBuilder
{
    /// <summary>
    /// Scaffolds an empty game ready for authoring: every round and question exists with the
    /// right ordinals and point values, and only the prompts and answers need filling in.
    /// </summary>
    /// <remarks>
    /// No venue parameter: the game is played wherever its season is. See <c>Season.VenueId</c>.
    /// </remarks>
    public static Game CreateGame(
        Season season,
        DateTimeOffset scheduledFor,
        GameShape? shape = null,
        bool isDemo = false)
    {
        ArgumentNullException.ThrowIfNull(season);

        shape ??= GameShape.Standard;

        var game = new Game
        {
            SeasonId = season.Id,
            Season = season,
            ScheduledFor = scheduledFor,
            Status = GameStatus.Draft,
            IsDemo = isDemo,
            DisplayScene = DisplayScene.Welcome,
        };

        foreach (var roundShape in shape.Rounds)
        {
            game.Rounds.Add(CreateRound(game, season, roundShape));
        }

        if (shape.HasFinal)
        {
            game.Rounds.Add(CreateFinalRound(game, season, shape));
        }

        return game;
    }

    private static Round CreateRound(Game game, Season season, RoundShape shape)
    {
        var round = new Round
        {
            GameId = game.Id,
            Half = shape.Half,
            Ordinal = shape.Ordinal,
            Theme = string.Empty,
            RevealThemeUpFront = true,
        };

        for (var i = 1; i <= shape.QuestionCount; i++)
        {
            round.Questions.Add(NewQuestion(round, i, QuestionKind.Regular, season.RegularDefaults));
        }

        return round;
    }

    /// <summary>
    /// The final lives in its own round after the last regular round, so the display can treat
    /// it as its own moment rather than question 3 of round 4.
    /// </summary>
    private static Round CreateFinalRound(Game game, Season season, GameShape shape)
    {
        var lastSecondHalfOrdinal = shape.Rounds
            .Where(r => r.Half == 2)
            .Select(r => r.Ordinal)
            .DefaultIfEmpty(0)
            .Max();

        var round = new Round
        {
            GameId = game.Id,
            Half = 2,
            Ordinal = lastSecondHalfOrdinal + 1,
            Theme = "Final Question",
            RevealThemeUpFront = true,
        };

        var final = NewQuestion(round, 1, QuestionKind.Final, season.FinalDefaults);

        // Scored as a single number rather than a breakdown. The host restructures the final from
        // week to week — different answer counts, different weightings — so pinning it to a fixed
        // component split would mean maintaining a model that is wrong most weeks. He reads the
        // sheet and enters what it earned; the app just needs the total to be right.
        final.ScoringMode = ScoringMode.DirectTotal;
        final.ArtistPoints = 0;
        final.TitlePoints = 0;
        final.AnswerPoints = season.FinalDefaults.Total;

        round.Questions.Add(final);

        return round;
    }

    private static Question NewQuestion(
        Round round,
        int ordinal,
        QuestionKind kind,
        ScoringTemplate defaults) => new()
        {
            RoundId = round.Id,
            Ordinal = ordinal,
            Kind = kind,
            Prompt = string.Empty,
            ArtistPoints = defaults.ArtistPoints,
            TitlePoints = defaults.TitlePoints,
            AnswerPoints = defaults.AnswerPoints,
            AllowsFirstCorrectBonus = true,
            FirstCorrectBonusPoints = defaults.FirstCorrectBonusPoints,
        };

    /// <summary>
    /// Copies a game's structure and content into a new night — the "clone last week" path.
    /// Teams, responses, and live state are deliberately not copied.
    /// </summary>
    /// <remarks>
    /// When <paramref name="targetSeason"/> is omitted, the clone stays in the same season (and
    /// therefore at the same venue). Pass a different season to reuse a question set at another
    /// venue — in that case <see cref="Game.IsDemo"/> is always cleared so a live night cloned
    /// from a practice run still counts toward the leaderboard.
    /// </remarks>
    public static Game CloneForNewNight(
        Game source,
        DateTimeOffset scheduledFor,
        Season? targetSeason = null)
    {
        ArgumentNullException.ThrowIfNull(source);

        var clone = new Game
        {
            SeasonId = targetSeason?.Id ?? source.SeasonId,
            Season = targetSeason ?? source.Season,
            ScheduledFor = scheduledFor,
            Status = GameStatus.Draft,
            IsDemo = targetSeason is null && source.IsDemo,
            DisplayScene = DisplayScene.Welcome,
        };

        foreach (var round in source.Rounds.OrderBy(r => r.Half).ThenBy(r => r.Ordinal))
        {
            var roundClone = new Round
            {
                GameId = clone.Id,
                Half = round.Half,
                Ordinal = round.Ordinal,
                Theme = round.Theme,
                RevealThemeUpFront = round.RevealThemeUpFront,
            };

            foreach (var question in round.Questions.OrderBy(q => q.Ordinal))
            {
                roundClone.Questions.Add(CloneQuestion(question, roundClone));
            }

            clone.Rounds.Add(roundClone);
        }

        return clone;
    }

    private static Question CloneQuestion(Question source, Round targetRound)
    {
        var clone = new Question
        {
            RoundId = targetRound.Id,
            Ordinal = source.Ordinal,
            Kind = source.Kind,
            ScoringMode = source.ScoringMode,
            Prompt = source.Prompt,
            ArtistAnswer = source.ArtistAnswer,
            TitleAnswer = source.TitleAnswer,
            AnswerText = source.AnswerText,
            HostNotes = source.HostNotes,
            ArtistPoints = source.ArtistPoints,
            TitlePoints = source.TitlePoints,
            AnswerPoints = source.AnswerPoints,
            AllowsFirstCorrectBonus = source.AllowsFirstCorrectBonus,
            FirstCorrectBonusPoints = source.FirstCorrectBonusPoints,
            // The clip is shared library content, so the reference carries over.
            AudioClipId = source.AudioClipId,
            ClipStartMs = source.ClipStartMs,
            ClipEndMs = source.ClipEndMs,
        };

        foreach (var part in source.AnswerParts.OrderBy(p => p.Ordinal))
        {
            clone.AnswerParts.Add(new AnswerPart
            {
                QuestionId = clone.Id,
                Ordinal = part.Ordinal,
                Prompt = part.Prompt,
                Text = part.Text,
                Points = part.Points,
            });
        }

        foreach (var bonus in source.BonusAnswers)
        {
            clone.BonusAnswers.Add(new BonusAnswer
            {
                QuestionId = clone.Id,
                Text = bonus.Text,
                Points = bonus.Points,
            });
        }

        return clone;
    }
}
