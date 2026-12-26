using SongClue.Core.Entities;
using SongClue.Core.Scoring;

namespace SongClue.Core.Tests;

public class GameStandingsTests
{
    [Fact]
    public void Teams_are_ordered_by_points_descending()
    {
        var q = TestGame.Regular();
        var lookup = TestGame.Lookup(q);

        var teams = new[]
        {
            TestGame.Registered("Quiz Khalifa", 1, TestGame.Sheet(q, artist: true)),
            TestGame.Registered("Sofa King Smart", 2, TestGame.PerfectSheet(q)),
            TestGame.Registered("Trivia Newton John", 3, TestGame.Sheet(q, artist: true, title: true)),
        };

        var board = Standings.ForGame(teams, lookup);

        Assert.Equal(["Sofa King Smart", "Trivia Newton John", "Quiz Khalifa"], board.Select(r => r.TeamName));
        Assert.Equal([10, 2, 1], board.Select(r => r.Points));
    }

    [Fact]
    public void Points_accumulate_across_every_question_in_the_game()
    {
        var q1 = TestGame.Regular();
        var q2 = TestGame.Regular();
        var lookup = TestGame.Lookup(q1, q2);

        var team = TestGame.Registered(
            "Let's Get Quizzical",
            1,
            TestGame.PerfectSheet(q1),
            TestGame.Sheet(q2, artist: true, title: true, answerPoints: 4));

        var row = Assert.Single(Standings.ForGame([team], lookup));

        Assert.Equal(16, row.Points);
        Assert.Equal(2, row.QuestionsScored);
    }

    [Fact]
    public void Ties_share_a_rank_and_the_next_rank_skips()
    {
        var q = TestGame.Regular();
        var lookup = TestGame.Lookup(q);

        var teams = new[]
        {
            TestGame.Registered("A", 1, TestGame.Sheet(q, artist: true, title: true)),
            TestGame.Registered("B", 2, TestGame.Sheet(q, artist: true, title: true)),
            TestGame.Registered("C", 3, TestGame.Sheet(q, artist: true)),
        };

        var board = Standings.ForGame(teams, lookup);

        Assert.Equal([1, 1, 3], board.Select(r => r.Rank));
    }

    [Fact]
    public void Equal_scores_break_on_first_correct_count_then_registration_order()
    {
        var q1 = TestGame.Regular();
        var q2 = TestGame.Regular();
        var lookup = TestGame.Lookup(q1, q2);

        // Both reach 11, but only the second team ever turned in a sheet first.
        // Slow: (1+1+4) + (1+1+3) = 11 across two questions, never first.
        var slowButSteady = TestGame.Registered(
            "Slow",
            1,
            TestGame.Sheet(q1, artist: true, title: true, answerPoints: 4),
            TestGame.Sheet(q2, artist: true, title: true, answerPoints: 3));

        var fastPerfect = TestGame.Registered("Fast", 2, TestGame.PerfectSheet(q1));
        fastPerfect.Responses[0].IsFirstCorrect = true;

        var board = Standings.ForGame([slowButSteady, fastPerfect], lookup);

        // Genuinely tied on points, so the first-correct count has to decide it.
        Assert.Equal(11, board[0].Points);
        Assert.Equal(11, board[1].Points);
        Assert.Equal("Fast", board[0].TeamName);
        Assert.Equal(1, board[0].FirstCorrectCount);
        Assert.Equal("Slow", board[1].TeamName);
        Assert.Equal(0, board[1].FirstCorrectCount);
    }

    [Fact]
    public void Ordering_is_a_total_order_so_the_board_never_reshuffles()
    {
        // A 60-inch display that reorders equal-scoring teams between renders looks broken,
        // so identical input must always produce identical output.
        var q = TestGame.Regular();
        var lookup = TestGame.Lookup(q);

        var teams = Enumerable.Range(1, 6)
            .Select(i => TestGame.Registered($"Team {i}", i, TestGame.Sheet(q, artist: true)))
            .ToArray();

        var first = Standings.ForGame(teams, lookup).Select(r => r.TeamName).ToList();
        var second = Standings.ForGame(teams.Reverse().ToArray(), lookup).Select(r => r.TeamName).ToList();

        Assert.Equal(first, second);
    }

    [Fact]
    public void A_registered_team_that_has_not_been_scored_yet_still_appears_on_zero()
    {
        var q = TestGame.Regular();
        var team = TestGame.Registered("Late Arrivals", 1);

        var row = Assert.Single(Standings.ForGame([team], TestGame.Lookup(q)));

        Assert.Equal(0, row.Points);
        Assert.Equal(0, row.QuestionsScored);
    }

    [Fact]
    public void Unsubmitted_sheets_do_not_count_toward_questions_scored()
    {
        var q1 = TestGame.Regular();
        var q2 = TestGame.Regular();

        var missed = TestGame.Sheet(q2, sequence: 2);
        missed.NotSubmitted = true;

        var team = TestGame.Registered("Bathroom Break", 1, TestGame.PerfectSheet(q1), missed);

        var row = Assert.Single(Standings.ForGame([team], TestGame.Lookup(q1, q2)));

        Assert.Equal(10, row.Points);
        Assert.Equal(1, row.QuestionsScored);
    }

    [Fact]
    public void First_correct_count_ignores_a_stale_flag_on_an_imperfect_sheet()
    {
        var q = TestGame.Regular();
        var sheet = TestGame.Sheet(q, artist: false, title: true, answerPoints: 8);
        sheet.IsFirstCorrect = true;

        var team = TestGame.Registered("Oops", 1, sheet);
        var row = Assert.Single(Standings.ForGame([team], TestGame.Lookup(q)));

        Assert.Equal(9, row.Points);
        Assert.Equal(0, row.FirstCorrectCount);
    }

    [Fact]
    public void Responses_to_questions_outside_the_lookup_are_ignored()
    {
        // Guards against a partially loaded graph quietly inflating scores.
        var included = TestGame.Regular();
        var excluded = TestGame.Regular();

        var team = TestGame.Registered(
            "Mystery",
            1,
            TestGame.PerfectSheet(included),
            TestGame.PerfectSheet(excluded, sequence: 2));

        var row = Assert.Single(Standings.ForGame([team], TestGame.Lookup(included)));

        Assert.Equal(10, row.Points);
    }
}

public class SeasonStandingsTests
{
    [Fact]
    public void Points_sum_across_every_game_a_team_played()
    {
        var teamId = Guid.CreateVersion7();
        var points = new[]
        {
            new TeamGamePoints(teamId, "Regulars", null, Guid.CreateVersion7(), 84, 2),
            new TeamGamePoints(teamId, "Regulars", null, Guid.CreateVersion7(), 91, 1),
            new TeamGamePoints(teamId, "Regulars", null, Guid.CreateVersion7(), 77, 0),
        };

        var row = Assert.Single(Standings.ForSeason(points));

        Assert.Equal(252, row.Points);
        Assert.Equal(3, row.GamesPlayed);
        Assert.Equal(3, row.FirstCorrectCount);
        Assert.Equal(91, row.BestGamePoints);
    }

    [Fact]
    public void A_renamed_team_keeps_its_points_and_shows_its_latest_name()
    {
        // Teams rename themselves mid-season. Because identity is the team row rather than
        // the string, the accumulated points follow them.
        var teamId = Guid.CreateVersion7();
        var points = new[]
        {
            new TeamGamePoints(teamId, "The Quiztakers", null, Guid.CreateVersion7(), 50, 0),
            new TeamGamePoints(teamId, "Quiztakers Reloaded", "#c8862a", Guid.CreateVersion7(), 60, 0),
        };

        var row = Assert.Single(Standings.ForSeason(points));

        Assert.Equal("Quiztakers Reloaded", row.TeamName);
        Assert.Equal("#c8862a", row.Color);
        Assert.Equal(110, row.Points);
    }

    [Fact]
    public void Season_leader_is_ranked_first_with_ties_sharing_a_rank()
    {
        var tiedA = Guid.CreateVersion7();
        var tiedB = Guid.CreateVersion7();
        var trailing = Guid.CreateVersion7();
        var game = Guid.CreateVersion7();

        var points = new[]
        {
            new TeamGamePoints(tiedA, "Alpha", null, game, 100, 0),
            new TeamGamePoints(tiedB, "Bravo", null, game, 100, 0),
            new TeamGamePoints(trailing, "Charlie", null, game, 90, 0),
        };

        var board = Standings.ForSeason(points);

        Assert.Equal([1, 1, 3], board.Select(r => r.Rank));
        Assert.Equal(90, board[2].Points);
    }

    [Fact]
    public void Season_ties_break_on_best_single_game_then_first_correct_count()
    {
        var consistent = Guid.CreateVersion7();
        var spiky = Guid.CreateVersion7();

        var points = new[]
        {
            new TeamGamePoints(consistent, "Consistent", null, Guid.CreateVersion7(), 75, 0),
            new TeamGamePoints(consistent, "Consistent", null, Guid.CreateVersion7(), 75, 0),
            new TeamGamePoints(spiky, "Spiky", null, Guid.CreateVersion7(), 110, 0),
            new TeamGamePoints(spiky, "Spiky", null, Guid.CreateVersion7(), 40, 0),
        };

        var board = Standings.ForSeason(points);

        Assert.Equal(150, board[0].Points);
        Assert.Equal("Spiky", board[0].TeamName);
        Assert.Equal(110, board[0].BestGamePoints);
    }

    [Fact]
    public void An_empty_season_produces_an_empty_board()
    {
        Assert.Empty(Standings.ForSeason([]));
    }
}

public class DemoGameExclusionTests
{
    [Fact]
    public void A_demo_game_contributes_nothing_to_the_season()
    {
        // Practice runs must never be able to pollute the leaderboard he awards prizes from.
        var q = TestGame.Regular();
        var game = new Game
        {
            IsDemo = true,
            GameTeams = { TestGame.Registered("Practice Team", 1, TestGame.PerfectSheet(q)) },
        };

        Assert.Empty(Standings.ToTeamGamePoints(game, TestGame.Lookup(q)));
    }

    [Fact]
    public void A_real_game_projects_one_row_per_team()
    {
        var q = TestGame.Regular();
        var game = new Game
        {
            IsDemo = false,
            GameTeams =
            {
                TestGame.Registered("Alpha", 1, TestGame.PerfectSheet(q)),
                TestGame.Registered("Bravo", 2, TestGame.Sheet(q, artist: true)),
            },
        };

        var projected = Standings.ToTeamGamePoints(game, TestGame.Lookup(q));

        Assert.Equal(2, projected.Count);
        Assert.All(projected, row => Assert.Equal(game.Id, row.GameId));
        Assert.Equal(10, projected.Single(r => r.TeamName == "Alpha").Points);
    }
}
