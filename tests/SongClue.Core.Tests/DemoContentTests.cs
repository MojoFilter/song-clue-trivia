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
    }

    [Fact]
    public void Every_round_has_a_theme()
    {
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();

        Assert.All(game.Rounds, r => Assert.False(string.IsNullOrWhiteSpace(r.Theme)));
    }

    [Fact]
    public void The_final_is_a_single_twenty_point_value_with_its_answers_written_out()
    {
        var game = DemoContent.CreateDemoSeason(GameNight).Games.Single();
        var final = game.Rounds.SelectMany(r => r.Questions).Single(q => q.Kind == QuestionKind.Final);

        Assert.Equal(ScoringMode.DirectTotal, final.ScoringMode);
        Assert.Equal(20, ScoreRules.MaxPoints(final));
        Assert.Empty(final.AnswerParts);

        // The answers still have to exist somewhere for him to read out and the display to show.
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
}
