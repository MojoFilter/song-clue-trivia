using SongClue.Core.Entities;

namespace SongClue.Core.Tests;

/// <summary>
/// Builders for the small object graphs the scoring rules operate on. Keeps each test to the
/// one or two values it actually cares about.
/// </summary>
internal static class TestGame
{
    /// <summary>A standard 1 + 1 + 8 question with a single lump answer.</summary>
    internal static Question Regular(int answerPoints = 8) => new()
    {
        Kind = QuestionKind.Regular,
        Prompt = "Which Florida city is this about?",
        ArtistAnswer = "Tom Petty",
        TitleAnswer = "American Girl",
        ArtistPoints = 1,
        TitlePoints = 1,
        AnswerPoints = answerPoints,
        AllowsFirstCorrectBonus = true,
        FirstCorrectBonusPoints = 1,
    };

    /// <summary>
    /// A multi-part question. Answer credit becomes the sum of the parts, so the caller
    /// controls the maximum by choosing how many parts and what each is worth.
    /// </summary>
    internal static Question WithParts(int partCount, int pointsEach = 2)
    {
        var question = new Question
        {
            Kind = QuestionKind.Final,
            Prompt = "Name all eight.",
            ArtistPoints = 1,
            TitlePoints = 1,
            AnswerPoints = 999, // deliberately wrong: parts must win
            AllowsFirstCorrectBonus = true,
            FirstCorrectBonusPoints = 1,
        };

        for (var i = 1; i <= partCount; i++)
        {
            question.AnswerParts.Add(new AnswerPart
            {
                QuestionId = question.Id,
                Ordinal = i,
                Text = $"Answer {i}",
                Points = pointsEach,
            });
        }

        return question;
    }

    internal static Question WithBonus(this Question question, int points)
    {
        question.BonusAnswers.Add(new BonusAnswer
        {
            QuestionId = question.Id,
            Text = "Bonus answer",
            Points = points,
        });

        return question;
    }

    /// <summary>A response for a lump-answer question.</summary>
    internal static Response Sheet(
        Question question,
        bool artist = false,
        bool title = false,
        int answerPoints = 0,
        int sequence = 1,
        Guid? gameTeamId = null) => new()
        {
            QuestionId = question.Id,
            GameTeamId = gameTeamId ?? Guid.CreateVersion7(),
            GotArtist = artist,
            GotTitle = title,
            AnswerPointsAwarded = answerPoints,
            ScoredSequence = sequence,
            ScoredAtUtc = new DateTimeOffset(2026, 8, 14, 19, 0, sequence % 60, TimeSpan.Zero),
        };

    /// <summary>A perfect sheet for whatever the question happens to be worth.</summary>
    internal static Response PerfectSheet(
        Question question,
        int sequence = 1,
        Guid? gameTeamId = null)
    {
        var response = Sheet(
            question,
            artist: true,
            title: true,
            answerPoints: Core.Scoring.ScoreRules.MaxAnswerPoints(question),
            sequence: sequence,
            gameTeamId: gameTeamId);

        return response.MarkParts(question, question.AnswerParts.Select(p => p.Ordinal).ToArray());
    }

    /// <summary>Marks the given 1-based answer-part ordinals correct on this response.</summary>
    internal static Response MarkParts(this Response response, Question question, params int[] ordinals)
    {
        foreach (var ordinal in ordinals)
        {
            var part = question.AnswerParts.Single(p => p.Ordinal == ordinal);

            response.ResponseParts.Add(new ResponsePart
            {
                ResponseId = response.Id,
                AnswerPartId = part.Id,
                AnswerPart = part,
                IsCorrect = true,
            });
        }

        return response;
    }

    /// <summary>Wraps responses into a registered team so standings can be exercised.</summary>
    internal static GameTeam Registered(
        string name,
        int registrationOrder,
        params Response[] responses)
    {
        var team = new Team { Name = name, NormalizedName = name.ToLowerInvariant() };
        var gameTeam = new GameTeam
        {
            TeamId = team.Id,
            Team = team,
            RegistrationOrder = registrationOrder,
            PlayerCount = 4,
        };

        foreach (var response in responses)
        {
            response.GameTeamId = gameTeam.Id;
            gameTeam.Responses.Add(response);
        }

        return gameTeam;
    }

    internal static Dictionary<Guid, Question> Lookup(params Question[] questions) =>
        questions.ToDictionary(q => q.Id);
}
