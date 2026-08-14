using SongClue.Core.Entities;
using SongClue.Core.Games;

namespace SongClue.Core.Seeding;

/// <summary>
/// Builds a complete, plausible night of trivia for practice runs and demos.
/// </summary>
/// <remarks>
/// Demo games are flagged <see cref="Game.IsDemo"/> so their scores can never reach the season
/// leaderboard. The host needs to rehearse the scoring flow before trusting it on a live night,
/// and a half-populated fixture wouldn't tell him anything useful — so this fills in every round
/// with real themes, answers, and a roster large enough to feel like a busy Tuesday.
/// </remarks>
public static class DemoContent
{
    private static readonly (string Theme, (string Prompt, string Artist, string Title, string Answer)[] Questions)[] Rounds =
    [
        ("Florida Places", [
            ("Which Florida city is the singer's hometown, name-dropped across his catalogue?",
                "Tom Petty", "American Girl", "Gainesville"),
            ("This band took its name from a Jacksonville gym teacher. Name the teacher.",
                "Lynyrd Skynyrd", "Free Bird", "Leonard Skinner"),
        ]),
        ("Birds of a Feather", [
            ("The clue song's title bird also names a Baltimore baseball team. Which bird?",
                "The Beatles", "Blackbird", "Oriole"),
            ("Which flightless bird shares its name with a New Zealand fruit?",
                "Fleetwood Mac", "Songbird", "Kiwi"),
        ]),
        ("One-Hit Wonders", [
            ("This 1997 hit's band was named after a hearing-aid brand. Name the brand.",
                "Chumbawamba", "Tubthumping", "Widex"),
            ("Which pasta shape shares its name with this artist's biggest hit?",
                "Los del Rio", "Macarena", "None - it's a dance"),
        ]),
        ("Numbers Game", [
            ("Add the two numbers in the clue song's title.",
                "Beatles", "When I'm Sixty-Four", "Sixty-four"),
            ("How many days does the clue song's title mention?",
                "Craig David", "7 Days", "Seven"),
        ]),
        ("Colour Coded", [
            ("Which colour completes the clue song's title, and what fruit shares it?",
                "Prince", "Purple Rain", "Purple - plum"),
            ("Name the colour in the title and the traffic-light position it occupies.",
                "Coldplay", "Yellow", "Yellow - middle"),
        ]),
        ("Weather Report", [
            ("What weather event titles the clue song?",
                "Creedence Clearwater Revival", "Have You Ever Seen the Rain", "Rain"),
            ("Which storm category tops the Saffir-Simpson scale?",
                "Neil Young", "Like a Hurricane", "Category 5"),
        ]),
        ("Food & Drink", [
            ("Which fruit is in the clue song's title?",
                "The Beatles", "Strawberry Fields Forever", "Strawberry"),
            ("Name the drink in the title and its main spirit.",
                "Jimmy Buffett", "Margaritaville", "Margarita - tequila"),
        ]),
        ("Movie Soundtracks", [
            ("Which 1980s boxing film features the clue song?",
                "Survivor", "Eye of the Tiger", "Rocky III"),
            ("Which Kevin Costner film made the clue song a standard?",
                "Whitney Houston", "I Will Always Love You", "The Bodyguard"),
        ]),
        ("Cover Versions", [
            ("Who wrote the clue song before this artist's famous cover?",
                "Johnny Cash", "Hurt", "Trent Reznor"),
            ("Which Dolly Parton song did this artist take to number one?",
                "Whitney Houston", "I Will Always Love You", "I Will Always Love You"),
        ]),
    ];

    private static readonly string[] FinalAnswers =
    [
        "Mercury", "Venus", "Earth", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune",
    ];

    private static readonly string[] DemoTeamNames =
    [
        "Quiz Khalifa",
        "Sofa King Smart",
        "Trivia Newton John",
        "Les Quizérables",
        "The Smartinis",
        "Beer Pressure",
        "Quizteama Aguilera",
        "Let's Get Quizzical",
        "Tequila Mockingbird",
        "Agatha Quiztie",
        "The Wing Kings",
        "E=MC Hammer",
        "Nacho Average Team",
        "Sparrow Chasers",
    ];

    /// <summary>The venue name demo games use, so repeated practice runs can share one row.</summary>
    public const string DemoVenueName = "The Practice Room";

    /// <summary>Creates a demo season with one fully authored game and a full roster.</summary>
    /// <param name="existingVenue">
    /// Reuse this venue instead of creating one. Without it, every practice run adds another
    /// identical venue to the host's list.
    /// </param>
    public static Season CreateDemoSeason(DateTimeOffset gameNight, Venue? existingVenue = null)
    {
        var season = new Season
        {
            Name = "Demo Season",
            // Random suffix, not a GUID prefix: version-7 GUIDs lead with a timestamp, so
            // slicing the front would produce near-identical slugs and collide on the unique
            // index for two practice seasons created in the same minute.
            Slug = $"demo-{Games.DisplayCode.New().ToLowerInvariant()}",
            StartsOn = DateOnly.FromDateTime(gameNight.Date),
            GameCount = 8,
            IsActive = false,
            PrizeNotes = "Practice season - not a real leaderboard.",
        };

        var venue = existingVenue ?? new Venue
        {
            Name = DemoVenueName,
            City = "Leesburg, FL",
            Notes = "Demo venue. Monitor is on the wall behind the bar.",
        };

        season.VenueId = venue.Id;
        season.Venue = venue;

        var game = GameBuilder.CreateGame(season, gameNight, GameShape.Standard, isDemo: true);

        FillContent(game);
        AddTeams(season, game, gameNight);

        season.Games.Add(game);

        return season;
    }

    private static void FillContent(Game game)
    {
        var regularRounds = game.Rounds
            .Where(r => r.Questions.All(q => q.Kind == QuestionKind.Regular))
            .OrderBy(r => r.Half)
            .ThenBy(r => r.Ordinal)
            .ToList();

        for (var i = 0; i < regularRounds.Count && i < Rounds.Length; i++)
        {
            var round = regularRounds[i];
            var (theme, questions) = Rounds[i];

            round.Theme = theme;

            var ordered = round.Questions.OrderBy(q => q.Ordinal).ToList();

            for (var j = 0; j < ordered.Count && j < questions.Length; j++)
            {
                var (prompt, artist, title, answer) = questions[j];
                var question = ordered[j];

                question.Prompt = prompt;
                question.ArtistAnswer = artist;
                question.TitleAnswer = title;
                question.AnswerText = answer;
            }
        }

        FillFinal(game);
    }

    private static void FillFinal(Game game)
    {
        var final = game.Rounds
            .SelectMany(r => r.Questions)
            .FirstOrDefault(q => q.Kind == QuestionKind.Final);

        if (final is null)
        {
            return;
        }

        final.Prompt = "Name all eight planets of the solar system, in order from the sun.";
        final.ArtistAnswer = "Gustav Holst";
        final.TitleAnswer = "The Planets";
        final.AnswerText = string.Join(", ", FinalAnswers);
        final.HostNotes = "Order matters. Accept phonetic spellings.";

        // Scored as a single number — see GameBuilder. The answers live in AnswerText for reading
        // out rather than as individually weighted parts.
        final.BonusAnswers.Add(new BonusAnswer
        {
            QuestionId = final.Id,
            Text = "Name the dwarf planet demoted in 2006 (Pluto)",
            Points = 2,
        });
    }

    private static void AddTeams(Season season, Game game, DateTimeOffset gameNight)
    {
        // A deterministic spread of head counts, so the roster looks like a real room without
        // needing a random source (which would make demo games irreproducible).
        var headCounts = new[] { 4, 2, 6, 3, 5, 4, 2, 7, 3, 4, 5, 2, 6, 3 };

        for (var i = 0; i < DemoTeamNames.Length; i++)
        {
            var team = new Team
            {
                SeasonId = season.Id,
                Name = DemoTeamNames[i],
                NormalizedName = Teams.TeamNaming.Normalize(DemoTeamNames[i]),
            };

            season.Teams.Add(team);

            game.GameTeams.Add(new GameTeam
            {
                GameId = game.Id,
                TeamId = team.Id,
                Team = team,
                PlayerCount = headCounts[i % headCounts.Length],
                JoinedAtUtc = gameNight.AddMinutes(-30 + i),
                RegistrationOrder = i + 1,
            });
        }
    }
}
