using SongClue.Core.Entities;
using SongClue.Core.Scoring;

namespace SongClue.Core.Tests;

public class MaxPointsTests
{
    [Fact]
    public void Regular_question_is_worth_ten()
    {
        var question = TestGame.Regular();

        Assert.Equal(8, ScoreRules.MaxAnswerPoints(question));
        Assert.Equal(10, ScoreRules.MaxPoints(question));
    }

    [Fact]
    public void Answer_parts_override_the_lump_answer_value()
    {
        // The builder sets AnswerPoints to 999 precisely so a regression that reads it
        // instead of summing the parts is impossible to miss.
        var question = TestGame.WithParts(partCount: 8, pointsEach: 2);

        Assert.Equal(16, ScoreRules.MaxAnswerPoints(question));
        Assert.Equal(18, ScoreRules.MaxPoints(question));
    }

    [Fact]
    public void Final_template_totals_twenty()
    {
        var final = ScoringTemplate.Final();

        Assert.Equal(20, final.Total);
    }

    [Fact]
    public void Regular_template_totals_ten()
    {
        Assert.Equal(10, ScoringTemplate.Regular().Total);
    }

    [Fact]
    public void Bonus_answers_are_not_part_of_the_headline_value()
    {
        var question = TestGame.Regular().WithBonus(3);

        Assert.Equal(10, ScoreRules.MaxPoints(question));
        Assert.Equal(3, ScoreRules.MaxBonusPoints(question));
    }
}

public class AnswerCreditTests
{
    [Fact]
    public void Partial_credit_sums_only_the_marked_parts()
    {
        var question = TestGame.WithParts(partCount: 8, pointsEach: 2);
        var sheet = TestGame.Sheet(question).MarkParts(question, 1, 2, 5);

        Assert.Equal(6, ScoreRules.AnswerPointsFor(question, sheet));
    }

    [Fact]
    public void Awarded_answer_points_cannot_exceed_the_maximum()
    {
        var question = TestGame.Regular(answerPoints: 8);
        var sheet = TestGame.Sheet(question, answerPoints: 500);

        Assert.Equal(8, ScoreRules.AnswerPointsFor(question, sheet));
    }

    [Fact]
    public void Negative_answer_points_clamp_to_zero()
    {
        var question = TestGame.Regular();
        var sheet = TestGame.Sheet(question, answerPoints: -5);

        Assert.Equal(0, ScoreRules.AnswerPointsFor(question, sheet));
    }

    [Fact]
    public void A_part_deleted_after_scoring_contributes_nothing()
    {
        // The host edits a question after some sheets are scored. The orphaned ResponsePart
        // must be ignored rather than throwing mid-game.
        var question = TestGame.WithParts(partCount: 3, pointsEach: 2);
        var sheet = TestGame.Sheet(question).MarkParts(question, 1, 2, 3);

        question.AnswerParts.RemoveAt(2);

        Assert.Equal(4, ScoreRules.AnswerPointsFor(question, sheet));
    }

    [Fact]
    public void An_unsubmitted_sheet_earns_nothing_even_if_marks_were_left_on_it()
    {
        var question = TestGame.Regular();
        var sheet = TestGame.Sheet(question, artist: true, title: true, answerPoints: 8);
        sheet.NotSubmitted = true;

        Assert.Equal(0, ScoreRules.AnswerPointsFor(question, sheet));
        Assert.Equal(0, ScoreRules.TotalFor(question, sheet));
    }
}

public class TotalForTests
{
    [Fact]
    public void Perfect_regular_sheet_scores_ten_before_the_bonus()
    {
        var question = TestGame.Regular();
        var sheet = TestGame.PerfectSheet(question);

        Assert.Equal(10, ScoreRules.TotalFor(question, sheet));
    }

    [Fact]
    public void First_correct_bonus_adds_one_on_top_of_a_perfect_sheet()
    {
        var question = TestGame.Regular();
        var sheet = TestGame.PerfectSheet(question);
        sheet.IsFirstCorrect = true;

        Assert.Equal(11, ScoreRules.TotalFor(question, sheet));
    }

    [Fact]
    public void Artist_and_title_are_worth_a_point_each()
    {
        var question = TestGame.Regular();

        Assert.Equal(1, ScoreRules.TotalFor(question, TestGame.Sheet(question, artist: true)));
        Assert.Equal(1, ScoreRules.TotalFor(question, TestGame.Sheet(question, title: true)));
        Assert.Equal(2, ScoreRules.TotalFor(question, TestGame.Sheet(question, artist: true, title: true)));
    }

    [Fact]
    public void Ad_hoc_bonus_points_are_added_but_capped_at_what_was_offered()
    {
        var question = TestGame.Regular().WithBonus(2);
        var sheet = TestGame.PerfectSheet(question);
        sheet.BonusPointsAwarded = 50;

        Assert.Equal(12, ScoreRules.TotalFor(question, sheet));
    }

    [Fact]
    public void Bonus_points_are_ignored_when_no_bonus_was_offered()
    {
        var question = TestGame.Regular();
        var sheet = TestGame.PerfectSheet(question);
        sheet.BonusPointsAwarded = 5;

        Assert.Equal(10, ScoreRules.TotalFor(question, sheet));
    }

    [Fact]
    public void First_correct_flag_pays_nothing_when_the_question_disallows_the_bonus()
    {
        var question = TestGame.Regular();
        question.AllowsFirstCorrectBonus = false;

        var sheet = TestGame.PerfectSheet(question);
        sheet.IsFirstCorrect = true;

        Assert.Equal(10, ScoreRules.TotalFor(question, sheet));
    }

    [Theory]
    [InlineData(false, true, 8)]  // missed artist
    [InlineData(true, true, 7)]   // partial answer
    [InlineData(false, false, 0)] // zero
    public void First_correct_flag_pays_nothing_when_the_sheet_is_not_all_correct(
        bool artist,
        bool title,
        int answerPoints)
    {
        var question = TestGame.Regular();
        var sheet = TestGame.Sheet(question, artist, title, answerPoints);
        sheet.IsFirstCorrect = true;

        var expected = (artist ? question.ArtistPoints : 0)
            + (title ? question.TitlePoints : 0)
            + answerPoints;

        Assert.Equal(expected, ScoreRules.TotalFor(question, sheet));
    }

    [Fact]
    public void A_perfect_final_scores_its_full_twenty()
    {
        // 1 artist + 1 title + 8 parts worth 2 each + 2 for arriving first.
        var final = TestGame.WithParts(partCount: 8, pointsEach: 2);
        final.FirstCorrectBonusPoints = 2;

        var sheet = TestGame.PerfectSheet(final);
        sheet.IsFirstCorrect = true;

        Assert.Equal(20, ScoreRules.TotalFor(final, sheet));
    }

    [Fact]
    public void Ten_sub_questions_with_no_artist_or_song_points_total_twenty()
    {
        var final = TestGame.WithParts(partCount: 10, pointsEach: 2);
        final.ArtistPoints = 0;
        final.TitlePoints = 0;

        Assert.Equal(20, ScoreRules.MaxPoints(final));

        var sheet = TestGame.Sheet(final, artist: false, title: false)
            .MarkParts(final, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10);

        Assert.True(ScoreRules.IsAllCorrect(final, sheet));
        Assert.Equal(20, ScoreRules.TotalFor(final, sheet));
    }

    [Fact]
    public void Nine_sub_questions_plus_artist_and_song_points_total_twenty()
    {
        var final = TestGame.WithParts(partCount: 9, pointsEach: 2);
        final.ArtistPoints = 1;
        final.TitlePoints = 1;

        Assert.Equal(20, ScoreRules.MaxPoints(final));

        var partial = TestGame.Sheet(final, artist: true, title: false)
            .MarkParts(final, 1, 2, 3, 4, 5, 6, 7, 8, 9);

        Assert.False(ScoreRules.IsAllCorrect(final, partial));
        Assert.Equal(19, ScoreRules.TotalFor(final, partial));

        var full = TestGame.PerfectSheet(final);
        Assert.True(ScoreRules.IsAllCorrect(final, full));
        Assert.Equal(20, ScoreRules.TotalFor(final, full));
    }
}

public class AllCorrectTests
{
    [Fact]
    public void Everything_right_is_all_correct()
    {
        var question = TestGame.Regular();

        Assert.True(ScoreRules.IsAllCorrect(question, TestGame.PerfectSheet(question)));
    }

    [Theory]
    [InlineData(false, true, 8)]  // missed the artist
    [InlineData(true, false, 8)]  // missed the title
    [InlineData(true, true, 7)]   // incomplete answer
    public void Anything_missing_is_not_all_correct(bool artist, bool title, int answerPoints)
    {
        var question = TestGame.Regular();
        var sheet = TestGame.Sheet(question, artist, title, answerPoints);

        Assert.False(ScoreRules.IsAllCorrect(question, sheet));
    }

    [Fact]
    public void An_unsubmitted_sheet_is_never_all_correct()
    {
        var question = TestGame.Regular();
        var sheet = TestGame.PerfectSheet(question);
        sheet.NotSubmitted = true;

        Assert.False(ScoreRules.IsAllCorrect(question, sheet));
    }

    [Fact]
    public void A_component_worth_nothing_cannot_be_got_wrong()
    {
        // The host sometimes doesn't award the artist point. That must not make the
        // question unwinnable for the first-correct bonus.
        var question = TestGame.Regular();
        question.ArtistPoints = 0;

        var sheet = TestGame.Sheet(question, artist: false, title: true, answerPoints: 8);

        Assert.True(ScoreRules.IsAllCorrect(question, sheet));
    }

    [Fact]
    public void A_question_worth_nothing_is_not_all_correct()
    {
        var question = TestGame.Regular(answerPoints: 0);
        question.ArtistPoints = 0;
        question.TitlePoints = 0;

        Assert.False(ScoreRules.IsAllCorrect(question, TestGame.Sheet(question)));
    }

    [Fact]
    public void Missing_an_ad_hoc_bonus_still_counts_as_all_correct()
    {
        // The bonus is extra credit. If it counted, the host adding one mid-question would
        // retroactively disqualify teams he had already scored.
        var question = TestGame.Regular().WithBonus(2);
        var sheet = TestGame.PerfectSheet(question);

        Assert.True(ScoreRules.IsAllCorrect(question, sheet));
    }

    [Fact]
    public void Every_part_is_required_on_a_multi_part_question()
    {
        var question = TestGame.WithParts(partCount: 8, pointsEach: 2);
        var sevenOfEight = TestGame.Sheet(question, artist: true, title: true)
            .MarkParts(question, 1, 2, 3, 4, 5, 6, 7);

        Assert.False(ScoreRules.IsAllCorrect(question, sevenOfEight));
        Assert.True(ScoreRules.IsAllCorrect(question, TestGame.PerfectSheet(question)));
    }
}

public class FirstCorrectSuggestionTests
{
    [Fact]
    public void The_earliest_scored_perfect_sheet_wins()
    {
        var question = TestGame.Regular();
        var third = TestGame.PerfectSheet(question, sequence: 3);
        var first = TestGame.PerfectSheet(question, sequence: 1);
        var second = TestGame.PerfectSheet(question, sequence: 2);

        var winner = ScoreRules.SuggestFirstCorrect(question, [third, first, second]);

        Assert.Equal(first.GameTeamId, winner);
    }

    [Fact]
    public void Imperfect_sheets_scored_earlier_are_skipped()
    {
        var question = TestGame.Regular();
        var early = TestGame.Sheet(question, artist: true, title: true, answerPoints: 6, sequence: 1);
        var laterButPerfect = TestGame.PerfectSheet(question, sequence: 2);

        var winner = ScoreRules.SuggestFirstCorrect(question, [early, laterButPerfect]);

        Assert.Equal(laterButPerfect.GameTeamId, winner);
    }

    [Fact]
    public void Nobody_perfect_means_no_suggestion()
    {
        var question = TestGame.Regular();
        var sheets = new[]
        {
            TestGame.Sheet(question, artist: true, sequence: 1),
            TestGame.Sheet(question, title: true, sequence: 2),
        };

        Assert.Null(ScoreRules.SuggestFirstCorrect(question, sheets));
    }

    [Fact]
    public void No_suggestion_when_the_question_disallows_the_bonus()
    {
        var question = TestGame.Regular();
        question.AllowsFirstCorrectBonus = false;

        var winner = ScoreRules.SuggestFirstCorrect(question, [TestGame.PerfectSheet(question)]);

        Assert.Null(winner);
    }

    [Fact]
    public void Duplicate_sequences_fall_back_to_scoring_time()
    {
        // A duplicate sequence is tolerated by design — the index on it is not unique, so a
        // collision must never fail a tap. Ordering has to stay deterministic regardless.
        var question = TestGame.Regular();
        var earlier = TestGame.PerfectSheet(question, sequence: 4);
        var later = TestGame.PerfectSheet(question, sequence: 4);

        earlier.ScoredAtUtc = new DateTimeOffset(2026, 8, 14, 19, 0, 10, TimeSpan.Zero);
        later.ScoredAtUtc = new DateTimeOffset(2026, 8, 14, 19, 0, 30, TimeSpan.Zero);

        Assert.Equal(earlier.GameTeamId, ScoreRules.SuggestFirstCorrect(question, [later, earlier]));
    }

    [Fact]
    public void An_unsubmitted_sheet_never_wins_the_bonus()
    {
        var question = TestGame.Regular();
        var ghost = TestGame.PerfectSheet(question, sequence: 1);
        ghost.NotSubmitted = true;
        var real = TestGame.PerfectSheet(question, sequence: 2);

        Assert.Equal(real.GameTeamId, ScoreRules.SuggestFirstCorrect(question, [ghost, real]));
    }
}

public class ScoredSequenceTests
{
    [Fact]
    public void The_first_sheet_on_a_question_is_sequence_one()
    {
        Assert.Equal(1, ScoreRules.NextScoredSequence([]));
    }

    [Fact]
    public void Sequence_continues_from_the_highest_so_far()
    {
        var question = TestGame.Regular();
        var existing = new[]
        {
            TestGame.Sheet(question, sequence: 1),
            TestGame.Sheet(question, sequence: 2),
            TestGame.Sheet(question, sequence: 3),
        };

        Assert.Equal(4, ScoreRules.NextScoredSequence(existing));
    }

    [Fact]
    public void Sequence_survives_a_deleted_response_without_reusing_its_number()
    {
        // Undo removes a response. Re-using its sequence would let a later sheet claim the
        // first-correct bonus ahead of teams already scored.
        var question = TestGame.Regular();
        var remaining = new[]
        {
            TestGame.Sheet(question, sequence: 1),
            TestGame.Sheet(question, sequence: 5),
        };

        Assert.Equal(6, ScoreRules.NextScoredSequence(remaining));
    }
}
