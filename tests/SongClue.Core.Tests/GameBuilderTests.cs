using SongClue.Core.Entities;
using SongClue.Core.Games;
using SongClue.Core.Scoring;

namespace SongClue.Core.Tests;

public class GameShapeTests
{
    [Fact]
    public void The_first_half_is_five_rounds_of_two()
    {
        var firstHalf = GameShape.Standard.Rounds.Where(r => r.Half == 1).ToList();

        Assert.Equal(5, firstHalf.Count);
        Assert.All(firstHalf, r => Assert.Equal(2, r.QuestionCount));
        Assert.Equal([1, 2, 3, 4, 5], firstHalf.Select(r => r.Ordinal));
    }

    [Fact]
    public void The_second_half_is_four_regular_rounds_plus_a_final()
    {
        var secondHalf = GameShape.Standard.Rounds.Where(r => r.Half == 2).ToList();

        Assert.Equal(4, secondHalf.Count);
        Assert.True(GameShape.Standard.HasFinal);
    }

    [Fact]
    public void The_standard_night_is_eighteen_questions_plus_the_final()
    {
        Assert.Equal(19, GameShape.Standard.QuestionCount);
    }
}

public class CreateGameTests
{
    private static Season NewSeason() => new()
    {
        Name = "Fall 2026",
        Slug = "fall-2026",
        StartsOn = new DateOnly(2026, 9, 1),
    };

    [Fact]
    public void Scaffolds_every_round_and_question_from_the_shape()
    {
        var game = GameBuilder.CreateGame(NewSeason(), DateTimeOffset.UtcNow);

        // Nine regular rounds plus the final's own round.
        Assert.Equal(10, game.Rounds.Count);
        Assert.Equal(19, game.Rounds.Sum(r => r.Questions.Count));
    }

    [Fact]
    public void A_new_game_starts_as_a_draft_on_the_welcome_screen()
    {
        var game = GameBuilder.CreateGame(NewSeason(), DateTimeOffset.UtcNow);

        Assert.Equal(GameStatus.Draft, game.Status);
        Assert.Equal(DisplayScene.Welcome, game.DisplayScene);
        Assert.Null(game.CurrentQuestionId);
    }

    [Fact]
    public void Every_game_gets_its_own_display_token()
    {
        var first = GameBuilder.CreateGame(NewSeason(), DateTimeOffset.UtcNow);
        var second = GameBuilder.CreateGame(NewSeason(), DateTimeOffset.UtcNow);

        Assert.NotEqual(first.DisplayToken, second.DisplayToken);
        Assert.NotEmpty(first.DisplayToken);
    }

    [Fact]
    public void Regular_questions_inherit_the_seasons_point_defaults()
    {
        var season = NewSeason();
        season.RegularDefaults.AnswerPoints = 6;

        var game = GameBuilder.CreateGame(season, DateTimeOffset.UtcNow);
        var regular = game.Rounds
            .SelectMany(r => r.Questions)
            .First(q => q.Kind == QuestionKind.Regular);

        Assert.Equal(6, regular.AnswerPoints);
        Assert.Equal(8, ScoreRules.MaxPoints(regular));
    }

    [Fact]
    public void The_final_is_scored_as_a_single_number()
    {
        // The host restructures the final week to week, so it carries no component breakdown to
        // keep in sync — he reads the sheet and enters what it earned.
        var game = GameBuilder.CreateGame(NewSeason(), DateTimeOffset.UtcNow);
        var final = game.Rounds
            .SelectMany(r => r.Questions)
            .Single(q => q.Kind == QuestionKind.Final);

        Assert.Equal(ScoringMode.DirectTotal, final.ScoringMode);
        Assert.Empty(final.AnswerParts);
        Assert.Equal(0, final.ArtistPoints);
        Assert.Equal(0, final.TitlePoints);
    }

    [Fact]
    public void The_scaffolded_final_is_worth_exactly_the_seasons_final_total()
    {
        var season = NewSeason();
        var game = GameBuilder.CreateGame(season, DateTimeOffset.UtcNow);
        var final = game.Rounds.SelectMany(r => r.Questions).Single(q => q.Kind == QuestionKind.Final);

        Assert.Equal(season.FinalDefaults.Total, ScoreRules.MaxPoints(final));
        Assert.Equal(20, ScoreRules.MaxPoints(final));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(25)]
    [InlineData(30)]
    public void The_finals_value_follows_the_seasons_final_total(int total)
    {
        // Whatever total he sets, the whole thing is that one number.
        var season = NewSeason();
        season.FinalDefaults.AnswerPoints = total - season.FinalDefaults.ArtistPoints
            - season.FinalDefaults.TitlePoints;

        var game = GameBuilder.CreateGame(season, DateTimeOffset.UtcNow);
        var final = game.Rounds.SelectMany(r => r.Questions).Single(q => q.Kind == QuestionKind.Final);

        Assert.Equal(total, ScoreRules.MaxPoints(final));
    }

    [Fact]
    public void Regular_questions_still_use_the_component_breakdown()
    {
        var game = GameBuilder.CreateGame(NewSeason(), DateTimeOffset.UtcNow);
        var regular = game.Rounds
            .SelectMany(r => r.Questions)
            .Where(q => q.Kind == QuestionKind.Regular)
            .ToList();

        Assert.All(regular, q => Assert.Equal(ScoringMode.Components, q.ScoringMode));
        Assert.All(regular, q => Assert.Equal(10, ScoreRules.MaxPoints(q)));
    }

    [Fact]
    public void A_standard_night_totals_two_hundred_points()
    {
        // 18 regular questions at 10, plus a 20-point final.
        var game = GameBuilder.CreateGame(NewSeason(), DateTimeOffset.UtcNow);

        Assert.Equal(200, game.Rounds.SelectMany(r => r.Questions).Sum(ScoreRules.MaxPoints));
    }

    [Fact]
    public void The_final_lives_in_its_own_round_after_the_regular_ones()
    {
        var game = GameBuilder.CreateGame(NewSeason(), DateTimeOffset.UtcNow);
        var finalRound = game.Rounds.Single(r => r.Questions.Any(q => q.Kind == QuestionKind.Final));

        Assert.Equal(2, finalRound.Half);
        Assert.Equal(5, finalRound.Ordinal);
        Assert.Single(finalRound.Questions);
    }

    [Fact]
    public void Round_positions_are_unique_within_a_half()
    {
        // The database enforces this too; catching it here makes the failure legible.
        var game = GameBuilder.CreateGame(NewSeason(), DateTimeOffset.UtcNow);
        var positions = game.Rounds.Select(r => (r.Half, r.Ordinal)).ToList();

        Assert.Equal(positions.Count, positions.Distinct().Count());
    }

    [Fact]
    public void A_short_shape_produces_a_shorter_night()
    {
        var game = GameBuilder.CreateGame(
            NewSeason(),
            DateTimeOffset.UtcNow,
            GameShape.Short);

        Assert.Equal(7, game.Rounds.Sum(r => r.Questions.Count));
    }

    [Fact]
    public void A_demo_game_is_flagged_so_it_cannot_reach_the_leaderboard()
    {
        var game = GameBuilder.CreateGame(
            NewSeason(),
            DateTimeOffset.UtcNow,
            isDemo: true);

        Assert.True(game.IsDemo);
        Assert.Empty(Standings.ToTeamGamePoints(game, TestGame.Lookup()));
    }
}

public class CloneForNewNightTests
{
    private static Game AuthoredGame()
    {
        var season = new Season { Name = "Fall 2026", Slug = "fall-2026" };
        var game = GameBuilder.CreateGame(season, new DateTimeOffset(2026, 9, 1, 19, 0, 0, TimeSpan.Zero));

        var round = game.Rounds.First();
        round.Theme = "One-Hit Wonders";
        round.RevealThemeUpFront = false;

        var question = round.Questions.First();
        question.Prompt = "Which Florida city?";
        question.ArtistAnswer = "Tom Petty";
        question.TitleAnswer = "American Girl";
        question.AnswerText = "Gainesville";
        question.HostNotes = "Accept 'Gainsville'.";
        question.BonusAnswers.Add(new BonusAnswer { Text = "Name the album", Points = 2 });

        return game;
    }

    [Fact]
    public void Content_carries_over_to_the_new_night()
    {
        var clone = GameBuilder.CloneForNewNight(
            AuthoredGame(),
            new DateTimeOffset(2026, 9, 8, 19, 0, 0, TimeSpan.Zero));

        var round = clone.Rounds.First();
        var question = round.Questions.First();

        Assert.Equal("One-Hit Wonders", round.Theme);
        Assert.False(round.RevealThemeUpFront);
        Assert.Equal("Which Florida city?", question.Prompt);
        Assert.Equal("Gainesville", question.AnswerText);
        Assert.Equal("Accept 'Gainsville'.", question.HostNotes);
        Assert.Equal(2, question.BonusAnswers.Single().Points);
    }

    [Fact]
    public void The_clone_is_a_fresh_draft_with_its_own_identity()
    {
        var source = AuthoredGame();
        var newDate = new DateTimeOffset(2026, 9, 8, 19, 0, 0, TimeSpan.Zero);

        var clone = GameBuilder.CloneForNewNight(source, newDate);

        Assert.NotEqual(source.Id, clone.Id);
        Assert.NotEqual(source.DisplayToken, clone.DisplayToken);
        Assert.Equal(newDate, clone.ScheduledFor);
        Assert.Equal(GameStatus.Draft, clone.Status);
    }

    [Fact]
    public void Teams_and_scores_are_not_copied_forward()
    {
        // Cloning last week's questions must not clone last week's results.
        var source = AuthoredGame();
        source.GameTeams.Add(new GameTeam { GameId = source.Id, PlayerCount = 4 });
        source.Status = GameStatus.Complete;

        var clone = GameBuilder.CloneForNewNight(source, DateTimeOffset.UtcNow);

        Assert.Empty(clone.GameTeams);
        Assert.All(clone.Rounds.SelectMany(r => r.Questions), q => Assert.Empty(q.Responses));
    }

    [Fact]
    public void Cloned_questions_are_new_rows_not_shared_references()
    {
        var source = AuthoredGame();
        var clone = GameBuilder.CloneForNewNight(source, DateTimeOffset.UtcNow);

        var sourceQuestion = source.Rounds.First().Questions.First();
        var clonedQuestion = clone.Rounds.First().Questions.First();

        Assert.NotEqual(sourceQuestion.Id, clonedQuestion.Id);
        Assert.Equal(clone.Rounds.First().Id, clonedQuestion.RoundId);

        // Editing the clone must not reach back into the original night.
        clonedQuestion.Prompt = "Changed";
        Assert.Equal("Which Florida city?", sourceQuestion.Prompt);
    }

    [Fact]
    public void The_finals_scoring_mode_and_value_are_cloned()
    {
        var source = AuthoredGame();
        var clone = GameBuilder.CloneForNewNight(source, DateTimeOffset.UtcNow);

        var final = clone.Rounds.SelectMany(r => r.Questions).Single(q => q.Kind == QuestionKind.Final);
        var sourceFinal = source.Rounds.SelectMany(r => r.Questions).Single(q => q.Kind == QuestionKind.Final);

        Assert.Equal(ScoringMode.DirectTotal, final.ScoringMode);
        Assert.Equal(ScoreRules.MaxPoints(sourceFinal), ScoreRules.MaxPoints(final));
    }

    [Fact]
    public void A_questions_scoring_mode_survives_cloning()
    {
        // A regular question the host switched to a single value must not silently revert to a
        // component breakdown next week.
        var source = AuthoredGame();
        var question = source.Rounds.First().Questions.First();
        question.ScoringMode = ScoringMode.DirectTotal;
        question.ArtistPoints = 0;
        question.TitlePoints = 0;
        question.AnswerPoints = 12;

        var clone = GameBuilder.CloneForNewNight(source, DateTimeOffset.UtcNow);
        var cloned = clone.Rounds.First().Questions.First();

        Assert.Equal(ScoringMode.DirectTotal, cloned.ScoringMode);
        Assert.Equal(12, ScoreRules.MaxPoints(cloned));
    }

    [Fact]
    public void Sub_question_prompts_survive_cloning()
    {
        var source = AuthoredGame();
        var final = source.Rounds.SelectMany(r => r.Questions).Single(q => q.Kind == QuestionKind.Final);
        final.AnswerParts.Add(new AnswerPart
        {
            QuestionId = final.Id,
            Ordinal = 1,
            Prompt = "What is the capital of Florida?",
            Text = "Tallahassee",
            Points = 2,
        });

        var clone = GameBuilder.CloneForNewNight(source, DateTimeOffset.UtcNow);
        var clonedPart = Assert.Single(
            clone.Rounds.SelectMany(r => r.Questions).Single(q => q.Kind == QuestionKind.Final).AnswerParts);

        Assert.Equal("What is the capital of Florida?", clonedPart.Prompt);
        Assert.Equal("Tallahassee", clonedPart.Text);
        Assert.Equal(2, clonedPart.Points);
    }

    [Fact]
    public void Cloning_into_another_season_moves_the_game_and_clears_demo_flag()
    {
        var source = AuthoredGame();
        source.IsDemo = true;

        var otherVenue = new Venue { Name = "Wednesday Pub", City = "Tavares, FL" };
        var targetSeason = new Season
        {
            Name = "Fall 2026",
            Slug = "wednesday-pub-fall-2026",
            VenueId = otherVenue.Id,
            Venue = otherVenue,
            StartsOn = new DateOnly(2026, 9, 2),
        };

        var clone = GameBuilder.CloneForNewNight(
            source,
            new DateTimeOffset(2026, 9, 9, 23, 0, 0, TimeSpan.Zero),
            targetSeason);

        Assert.Equal(targetSeason.Id, clone.SeasonId);
        Assert.Same(targetSeason, clone.Season);
        Assert.Same(otherVenue, clone.Venue);
        Assert.False(clone.IsDemo);
        Assert.Equal("One-Hit Wonders", clone.Rounds.First().Theme);
    }
}
