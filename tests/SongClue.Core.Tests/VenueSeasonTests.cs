using SongClue.Core.Entities;
using SongClue.Core.Games;
using SongClue.Core.Scoring;

namespace SongClue.Core.Tests;

/// <summary>
/// A season belongs to one venue, and several seasons run concurrently at different venues. The
/// venue — not the calendar — is what separates one competition from another.
/// </summary>
public class VenueSeasonTests
{
    private static readonly DateTimeOffset Night =
        new(2026, 9, 1, 19, 0, 0, TimeSpan.Zero);

    private static Season SeasonAt(Venue venue, string name = "Fall 2026")
    {
        var season = new Season
        {
            Name = name,
            Slug = $"{name.ToLowerInvariant().Replace(' ', '-')}-{venue.Name.ToLowerInvariant()}",
            StartsOn = DateOnly.FromDateTime(Night.Date),
            VenueId = venue.Id,
            Venue = venue,
        };

        venue.Seasons.Add(season);

        return season;
    }

    [Fact]
    public void A_game_takes_its_venue_from_its_season()
    {
        var venue = new Venue { Name = "Marmadukes Lodge", City = "Ocala, FL" };
        var season = SeasonAt(venue);

        var game = GameBuilder.CreateGame(season, Night);

        Assert.Same(venue, game.Venue);
        Assert.Equal("Marmadukes Lodge", game.Venue?.Name);
    }

    [Fact]
    public void A_game_whose_season_is_not_loaded_reports_no_venue_rather_than_throwing()
    {
        // Game.Venue reads through Season, so a partially loaded graph must degrade quietly —
        // the venue name appears in headers and on the audience display.
        var game = new Game { SeasonId = Guid.CreateVersion7() };

        Assert.Null(game.Venue);
    }

    [Fact]
    public void Concurrent_seasons_at_different_venues_are_separate_competitions()
    {
        var marmadukes = new Venue { Name = "Marmadukes Lodge" };
        var copp = new Venue { Name = "Copp Brewery" };

        var seasonA = SeasonAt(marmadukes);
        var seasonB = SeasonAt(copp);

        var gameA = GameBuilder.CreateGame(seasonA, Night);
        var gameB = GameBuilder.CreateGame(seasonB, Night);

        Assert.NotEqual(seasonA.Id, seasonB.Id);
        Assert.Equal("Marmadukes Lodge", gameA.Venue?.Name);
        Assert.Equal("Copp Brewery", gameB.Venue?.Name);
    }

    [Fact]
    public void The_same_team_name_at_two_venues_keeps_two_separate_standings()
    {
        // Teams are season-scoped, so with one season per venue a team at one pub never pools
        // points with a same-named team at another. That is what keeps the two prizes honest.
        var marmadukes = new Venue { Name = "Marmadukes Lodge" };
        var copp = new Venue { Name = "Copp Brewery" };

        var seasonA = SeasonAt(marmadukes);
        var seasonB = SeasonAt(copp);

        var teamAtA = new Team { SeasonId = seasonA.Id, Name = "Quiz Khalifa", NormalizedName = "quiz khalifa" };
        var teamAtB = new Team { SeasonId = seasonB.Id, Name = "Quiz Khalifa", NormalizedName = "quiz khalifa" };

        var boardA = Standings.ForSeason([
            new TeamGamePoints(teamAtA.Id, teamAtA.Name, null, Guid.CreateVersion7(), 90, 1),
        ]);

        var boardB = Standings.ForSeason([
            new TeamGamePoints(teamAtB.Id, teamAtB.Name, null, Guid.CreateVersion7(), 40, 0),
        ]);

        Assert.NotEqual(teamAtA.Id, teamAtB.Id);
        Assert.Equal(90, Assert.Single(boardA).Points);
        Assert.Equal(40, Assert.Single(boardB).Points);
    }

    [Fact]
    public void A_venue_holds_every_season_ever_run_there()
    {
        var venue = new Venue { Name = "Marmadukes Lodge" };

        SeasonAt(venue, "Spring 2026");
        SeasonAt(venue, "Fall 2026");

        Assert.Equal(2, venue.Seasons.Count);
        Assert.All(venue.Seasons, s => Assert.Equal(venue.Id, s.VenueId));
    }

    [Fact]
    public void A_cloned_night_stays_at_the_same_venue()
    {
        var venue = new Venue { Name = "Copp Brewery" };
        var season = SeasonAt(venue);
        var source = GameBuilder.CreateGame(season, Night);

        var clone = GameBuilder.CloneForNewNight(source, Night.AddDays(7));

        Assert.Equal(season.Id, clone.SeasonId);
        Assert.Equal("Copp Brewery", clone.Venue?.Name);
    }

    [Fact]
    public void A_season_without_a_venue_is_still_usable()
    {
        // Nullable so an existing season can be migrated or set up before the venue is confirmed.
        // Nothing should crash; the UI just shows "No venue".
        var season = new Season { Name = "Unassigned", Slug = "unassigned" };
        var game = GameBuilder.CreateGame(season, Night);

        Assert.Null(season.VenueId);
        Assert.Null(game.Venue);
        Assert.Equal(19, game.Rounds.Sum(r => r.Questions.Count));
    }
}
