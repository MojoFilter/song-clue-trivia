using SongClue.Core.Entities;
using SongClue.Core.Scoring;

namespace SongClue.Core.Tests;

/// <summary>
/// The final is scored as one number rather than a breakdown, because the host restructures it
/// week to week. These cover that path through the existing scoring rules — no special-casing was
/// needed: a question with artist and title worth zero and no parts already behaves this way.
/// </summary>
public class DirectTotalScoringTests
{
    /// <summary>A 20-point final scored as a single value.</summary>
    private static Question Final(int worth = 20) => new()
    {
        Kind = QuestionKind.Final,
        ScoringMode = ScoringMode.DirectTotal,
        Prompt = "Name all eight planets, in order from the sun.",
        AnswerText = "Mercury, Venus, Earth, Mars, Jupiter, Saturn, Uranus, Neptune",
        ArtistPoints = 0,
        TitlePoints = 0,
        AnswerPoints = worth,
        AllowsFirstCorrectBonus = true,
        FirstCorrectBonusPoints = 1,
    };

    private static Response Sheet(Question question, int awarded, int sequence = 1) => new()
    {
        QuestionId = question.Id,
        GameTeamId = Guid.CreateVersion7(),
        AnswerPointsAwarded = awarded,
        ScoredSequence = sequence,
        ScoredAtUtc = new DateTimeOffset(2026, 8, 18, 21, 0, sequence % 60, TimeSpan.Zero),
    };

    [Fact]
    public void The_whole_question_is_one_value()
    {
        var final = Final();

        Assert.Equal(20, ScoreRules.MaxPoints(final));
        Assert.Equal(20, ScoreRules.MaxAnswerPoints(final));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(13)]
    [InlineData(20)]
    public void The_entered_number_is_what_the_team_scores(int awarded)
    {
        var final = Final();

        Assert.Equal(awarded, ScoreRules.TotalFor(final, Sheet(final, awarded)));
    }

    [Fact]
    public void A_value_above_the_questions_worth_is_clamped()
    {
        var final = Final();

        Assert.Equal(20, ScoreRules.TotalFor(final, Sheet(final, 500)));
    }

    [Fact]
    public void A_negative_value_is_clamped_to_zero()
    {
        var final = Final();

        Assert.Equal(0, ScoreRules.TotalFor(final, Sheet(final, -5)));
    }

    [Fact]
    public void Full_marks_counts_as_all_correct()
    {
        // Artist and title are worth nothing here, so "all correct" reduces to the answer being
        // at its maximum — which is what makes the first-correct bonus still work.
        var final = Final();

        Assert.True(ScoreRules.IsAllCorrect(final, Sheet(final, 20)));
        Assert.False(ScoreRules.IsAllCorrect(final, Sheet(final, 19)));
    }

    [Fact]
    public void The_first_correct_bonus_still_applies_on_top()
    {
        var final = Final();
        final.FirstCorrectBonusPoints = 2;

        var sheet = Sheet(final, 20);
        sheet.IsFirstCorrect = true;

        Assert.Equal(22, ScoreRules.TotalFor(final, sheet));
    }

    [Fact]
    public void The_first_correct_bonus_is_suggested_for_the_earliest_full_sheet()
    {
        var final = Final();
        var partial = Sheet(final, 18, sequence: 1);
        var full = Sheet(final, 20, sequence: 2);

        Assert.Equal(full.GameTeamId, ScoreRules.SuggestFirstCorrect(final, [partial, full]));
    }

    [Fact]
    public void An_unsubmitted_sheet_scores_nothing()
    {
        var final = Final();
        var sheet = Sheet(final, 20);
        sheet.NotSubmitted = true;

        Assert.Equal(0, ScoreRules.TotalFor(final, sheet));
        Assert.False(ScoreRules.IsAllCorrect(final, sheet));
    }

    [Fact]
    public void Ad_hoc_bonus_points_still_stack_on_a_direct_total()
    {
        var final = Final();
        final.BonusAnswers.Add(new BonusAnswer { QuestionId = final.Id, Text = "Name Pluto", Points = 2 });

        var sheet = Sheet(final, 20);
        sheet.BonusPointsAwarded = 2;

        Assert.Equal(22, ScoreRules.TotalFor(final, sheet));
    }

    [Fact]
    public void Changing_the_questions_worth_between_games_needs_no_migration_of_scores()
    {
        // The point of scoring by a single number: he can rebuild the final however he likes and
        // an already-scored sheet still evaluates against whatever the question now says.
        var final = Final(worth: 20);
        var sheet = Sheet(final, 16);

        Assert.Equal(16, ScoreRules.TotalFor(final, sheet));

        final.AnswerPoints = 30;
        Assert.Equal(16, ScoreRules.TotalFor(final, sheet));

        // Lowering the ceiling below an awarded value clamps rather than throwing.
        final.AnswerPoints = 10;
        Assert.Equal(10, ScoreRules.TotalFor(final, sheet));
    }

    [Fact]
    public void A_direct_total_question_contributes_normally_to_standings()
    {
        var final = Final();
        var regular = TestGame.Regular();

        var team = TestGame.Registered(
            "Quiz Khalifa",
            1,
            TestGame.PerfectSheet(regular),
            Sheet(final, 17, sequence: 2));

        var row = Assert.Single(Standings.ForGame([team], TestGame.Lookup(regular, final)));

        Assert.Equal(27, row.Points);
        Assert.Equal(2, row.QuestionsScored);
    }

    [Fact]
    public void Direct_total_with_structured_sub_questions_still_scores_by_entered_total()
    {
        var final = Final(worth: 20);
        for (var i = 1; i <= 10; i++)
        {
            final.AnswerParts.Add(new AnswerPart
            {
                QuestionId = final.Id,
                Ordinal = i,
                Prompt = $"Sub-question {i}?",
                Text = $"Answer {i}",
                Points = 3, // deliberately sums to 30, not 20
            });
        }

        Assert.True(final.HasSubQuestions);
        Assert.True(final.IsWritten);
        Assert.Equal(20, ScoreRules.MaxAnswerPoints(final));
        Assert.Equal(20, ScoreRules.MaxPoints(final));

        var partial = Sheet(final, awarded: 14, sequence: 1);
        partial.MarkParts(final, 1, 2, 3); // ignored under DirectTotal

        Assert.Equal(14, ScoreRules.TotalFor(final, partial));
        Assert.False(ScoreRules.IsAllCorrect(final, partial));

        var full = Sheet(final, awarded: 20, sequence: 2);
        Assert.Equal(20, ScoreRules.TotalFor(final, full));
        Assert.True(ScoreRules.IsAllCorrect(final, full));
        Assert.Equal(full.GameTeamId, ScoreRules.SuggestFirstCorrect(final, [partial, full]));
    }
}
