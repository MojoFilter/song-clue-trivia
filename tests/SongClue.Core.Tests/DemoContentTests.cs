using SongClue.Core.Entities;
using SongClue.Core.Scoring;
using SongClue.Core.Seeding;
using SongClue.Core.Teams;

namespace SongClue.Core.Tests;

public class DemoContentTests
{
    private static readonly DateTimeOffset GameNight =
        new(2026, 8, 18, 19, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_demo_season_has_one_fully_authored_game()
    {
        var season = DemoContent.CreateDemoSeason(GameNight);
        var game = Assert.Single(season.Games);

        Assert.True(game.IsDemo);
        Assert.Equal(19, game.Rounds.Sum(r => r.Questions.Count));
    }

    [Fact]
    public void A_demo_season_is_attached_to_the_practice_venue()
    {
        var season = DemoContent.CreateDemoSeason(GameNight);

        Assert.NotNull(season.Venue);
        Assert.Equal(DemoContent.DemoVenueName, season.Venue!.Name);
        Assert.Equal(season.VenueId, season.Venue.Id);

        // And the game reads its venue through the season.
        Assert.Equal(DemoContent.DemoVenueName, season.Games.Single().Venue?.Name);
    }

    [Fact]
    public void Repeated_practice_runs_reuse_one_venue()
    {
        // Otherwise every rehearsal adds another identical row to the host's venue list.
        var shared = new Venue { Name = DemoContent.DemoVenueName };

        var first = DemoContent.CreateDemoSeason(GameNight, shared);
        var second = DemoContent.CreateDemoSeason(GameNight, shared);

        Assert.Equal(shared.Id, first.VenueId);
        Assert.Equal(shared.Id, second.VenueId);
    }

    [Fact]
    public void Every_question_has_a_prompt_and_an_answer()
    {
        // A half-populated fixture would teach the host nothing about the real flow.
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();
        var questions = game.Rounds.SelectMany(r => r.Questions).ToList();

        Assert.All(questions, q => Assert.False(string.IsNullOrWhiteSpace(q.Prompt)));
        Assert.All(questions, q => Assert.False(string.IsNullOrWhiteSpace(q.ArtistAnswer)));
        Assert.All(questions, q => Assert.False(string.IsNullOrWhiteSpace(q.TitleAnswer)));
        Assert.All(questions, q => Assert.False(string.IsNullOrWhiteSpace(q.AnswerText)));
        Assert.All(questions, q => Assert.False(string.IsNullOrWhiteSpace(q.HostNotes)));
    }

    [Fact]
    public void Every_round_has_a_theme()
    {
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();

        Assert.All(game.Rounds, r => Assert.False(string.IsNullOrWhiteSpace(r.Theme)));
    }

    [Fact]
    public void The_final_is_a_single_twenty_point_value_with_structured_sub_questions()
    {
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();
        var final = game.Rounds.SelectMany(r => r.Questions).Single(q => q.Kind == QuestionKind.Final);

        Assert.Equal(ScoringMode.DirectTotal, final.ScoringMode);
        Assert.Equal(20, ScoreRules.MaxPoints(final));
        Assert.InRange(final.AnswerParts.Count, 8, 10);
        Assert.True(final.HasSubQuestions);
        Assert.All(final.AnswerParts, p =>
        {
            Assert.False(string.IsNullOrWhiteSpace(p.Prompt));
            Assert.False(string.IsNullOrWhiteSpace(p.Text));
        });

        // The summary answers still exist for reading out directly.
        Assert.Contains("Mercury", final.AnswerText);
        Assert.Contains("Neptune", final.AnswerText);
        Assert.Single(final.BonusAnswers);
    }

    [Fact]
    public void The_roster_is_big_enough_to_feel_like_a_busy_night()
    {
        var season = DemoContent.CreateDemoSeason(GameNight);
        var game = season.Games.Single();

        Assert.Equal(14, game.GameTeams.Count);
        Assert.Equal(14, season.Teams.Count);
        Assert.All(game.GameTeams, gt => Assert.InRange(gt.PlayerCount, 1, 10));
    }

    [Fact]
    public void Team_names_are_normalized_so_registration_can_match_them()
    {
        var season = DemoContent.CreateDemoSeason(GameNight);

        Assert.All(season.Teams, t =>
            Assert.Equal(TeamNaming.Normalize(t.Name), t.NormalizedName));
    }

    [Fact]
    public void Registration_order_is_unique_and_sequential()
    {
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();
        var orders = game.GameTeams.Select(gt => gt.RegistrationOrder).OrderBy(x => x).ToList();

        Assert.Equal(Enumerable.Range(1, game.GameTeams.Count), orders);
    }

    [Fact]
    public void Two_demo_seasons_created_together_get_distinct_slugs()
    {
        // Version-7 GUIDs lead with a timestamp, so a slug built from the front of one would
        // collide here — and Season.Slug is uniquely indexed, so the second insert would fail.
        var slugs = Enumerable.Range(0, 50)
            .Select(_ => DemoContent.CreateDemoSeason(GameNight).Slug)
            .ToList();

        Assert.Equal(slugs.Count, slugs.Distinct().Count());
    }

    [Fact]
    public void Each_demo_game_gets_its_own_display_code()
    {
        var codes = Enumerable.Range(0, 50)
            .Select(_ => DemoContent.CreateDemoSeason(GameNight).Games.Single().DisplayToken)
            .ToList();

        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Fact]
    public void A_demo_game_contributes_nothing_to_season_standings()
    {
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();
        var questions = game.Rounds.SelectMany(r => r.Questions).ToDictionary(q => q.Id);

        Assert.Empty(Standings.ToTeamGamePoints(game, questions));
    }

    [Fact]
    public void A_full_demo_night_is_worth_two_hundred_points()
    {
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();

        Assert.Equal(200, game.Rounds.SelectMany(r => r.Questions).Sum(ScoreRules.MaxPoints));
    }

    [Fact]
    public void Prompts_are_general_trivia_without_referencing_the_clue_song()
    {
        string[] forbiddenPhrases =
        [
            "clue song",
            "song's title",
            "in the title",
            "this artist",
            "this band",
            "this singer",
            "the singer's",
        ];

        var games = Enumerable.Range(0, 40)
            .Select(seed => DemoContent.CreateDemoSeason(GameNight, random: new Random(seed)).Games.Single())
            .Prepend(DemoContent.CreateDemoSeason(GameNight).Games.Single());

        foreach (var game in games)
        {
            foreach (var question in game.Rounds.SelectMany(r => r.Questions))
            {
                foreach (var phrase in forbiddenPhrases)
                {
                    Assert.DoesNotContain(phrase, question.Prompt, StringComparison.OrdinalIgnoreCase);

                    foreach (var part in question.AnswerParts.Where(p => !string.IsNullOrWhiteSpace(p.Prompt)))
                    {
                        Assert.DoesNotContain(phrase, part.Prompt!, StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
        }
    }

    [Fact]
    public void Every_song_in_a_demo_game_is_distinct()
    {
        var games = Enumerable.Range(0, 40)
            .Select(seed => DemoContent.CreateDemoSeason(GameNight, random: new Random(seed)).Games.Single())
            .Prepend(DemoContent.CreateDemoSeason(GameNight).Games.Single());

        foreach (var game in games)
        {
            var songs = game.Rounds
                .SelectMany(r => r.Questions)
                .Select(q => (
                    Artist: q.ArtistAnswer!.Trim().ToLowerInvariant(),
                    Title: q.TitleAnswer!.Trim().ToLowerInvariant()))
                .ToList();

            Assert.Equal(19, songs.Count);
            Assert.Equal(songs.Count, songs.Distinct().Count());
        }
    }

    [Fact]
    public void Randomized_practice_games_vary_and_stay_worth_two_hundred_points()
    {
        var themeSequences = new HashSet<string>();
        var finalPrompts = new HashSet<string>();

        for (var seed = 0; seed < 25; seed++)
        {
            var game = DemoContent.CreateDemoSeason(GameNight, random: new Random(seed)).Games.Single();
            var questions = game.Rounds.SelectMany(r => r.Questions).ToList();

            Assert.Equal(19, questions.Count);
            Assert.Equal(200, questions.Sum(ScoreRules.MaxPoints));
            Assert.All(game.Rounds, r => Assert.False(string.IsNullOrWhiteSpace(r.Theme)));
            Assert.All(questions, q =>
            {
                Assert.False(string.IsNullOrWhiteSpace(q.Prompt));
                Assert.False(string.IsNullOrWhiteSpace(q.ArtistAnswer));
                Assert.False(string.IsNullOrWhiteSpace(q.TitleAnswer));
                Assert.False(string.IsNullOrWhiteSpace(q.AnswerText));
                Assert.False(string.IsNullOrWhiteSpace(q.HostNotes));
            });

            themeSequences.Add(string.Join("|", game.Rounds
                .OrderBy(r => r.Half)
                .ThenBy(r => r.Ordinal)
                .Select(r => r.Theme)));

            finalPrompts.Add(questions.Single(q => q.Kind == QuestionKind.Final).Prompt);
        }

        Assert.True(themeSequences.Count >= 2, "Expected randomized games to vary round themes.");
        Assert.True(finalPrompts.Count >= 2, "Expected randomized games to vary the final question.");
    }

    [Fact]
    public void Default_demo_game_includes_a_multi_part_regular_question_worth_ten_points()
    {
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();
        var romeoAndJuliet = game.Rounds
            .SelectMany(r => r.Questions)
            .Single(q => q.Kind == QuestionKind.Regular && q.AnswerText == "Romeo and Juliet");

        Assert.Equal(2, romeoAndJuliet.AnswerParts.Count);
        Assert.Equal(8, romeoAndJuliet.AnswerParts.Sum(p => p.Points));
        Assert.Equal(10, ScoreRules.MaxPoints(romeoAndJuliet));
    }

    [Fact]
    public void Default_demo_game_includes_a_regular_question_with_individual_sub_questions()
    {
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();
        var subQuestionSet = game.Rounds
            .SelectMany(r => r.Questions)
            .Single(q => q.Kind == QuestionKind.Regular && q.HasSubQuestions);

        Assert.Equal(2, subQuestionSet.AnswerParts.Count);
        Assert.All(subQuestionSet.AnswerParts, p =>
        {
            Assert.False(string.IsNullOrWhiteSpace(p.Prompt));
            Assert.False(string.IsNullOrWhiteSpace(p.Text));
        });
        Assert.Equal(10, ScoreRules.MaxPoints(subQuestionSet));
    }
}
