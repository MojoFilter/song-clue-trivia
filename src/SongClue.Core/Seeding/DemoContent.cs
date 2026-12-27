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
    private sealed record DemoPart(string Text, int Points, string? Prompt = null);

    private sealed record DemoQuestion(
        string Prompt,
        string Artist,
        string Title,
        string Answer,
        string HostNotes,
        DemoPart[]? Parts = null);

    private sealed record DemoRound(string Theme, DemoQuestion[] Questions);

    private sealed record DemoFinal(
        string Prompt,
        string Artist,
        string Title,
        string AnswerText,
        string HostNotes,
        string BonusText,
        int BonusPoints,
        DemoPart[] Parts);

    private static readonly DemoRound[] RoundBank =
    [
        new("History", [
            new(
                "In 1815, Napoleon Bonaparte suffered his final military defeat in Belgium at the Battle of what?",
                "ABBA",
                "Waterloo",
                "Waterloo",
                "Clue in title: 'Waterloo'. Accept 'Battle of Waterloo'."),
            new(
                "The 1914 assassination of which Austro-Hungarian archduke in Sarajevo sparked World War I?",
                "Franz Ferdinand",
                "Take Me Out",
                "Archduke Franz Ferdinand",
                "Clue in artist: Franz Ferdinand (and title 'Take Me Out' nods to his assassination). Accept 'Franz Ferdinand'."),
        ]),
        new("Geography", [
            new(
                "Located in northeastern Tanzania, what is the tallest mountain in Africa?",
                "Toto",
                "Africa",
                "Mount Kilimanjaro",
                "Clue in lyrics: 'As sure as Kilimanjaro rises like Olympus above the Serengeti.' Accept 'Kilimanjaro'."),
            new(
                "Located on the North Atlantic coast, which New England city is the capital and most populous city of Massachusetts?",
                "Boston",
                "More Than a Feeling",
                "Boston",
                "Clue in artist: Boston."),
        ]),
        new("Science & Space", [
            new(
                "What chemical element, atomic number 79, has the symbol Au from the Latin word 'aurum'?",
                "Neil Young",
                "Heart of Gold",
                "Gold",
                "Clue in title: 'Heart of Gold'."),
            new(
                "Named after the Roman god of war, which planet is home to Olympus Mons, the largest volcano in the solar system?",
                "Elton John",
                "Rocket Man",
                "Mars",
                "Clue in lyrics: 'Mars ain't the kind of place to raise your kids.'"),
        ]),
        new("Movies & TV", [
            new(
                "Which actor won Best Actor Oscars for 'On the Waterfront' and 'The Godfather'?",
                "Madonna",
                "Vogue",
                "Marlon Brando",
                "Clue in lyrics: spoken bridge names 'Marlon Brando, Jimmy Dean...' Accept 'Brando'."),
            new(
                "Who played aging Broadway star Margo Channing in the 1950 film 'All About Eve'?",
                "Kim Carnes",
                "Bette Davis Eyes",
                "Bette Davis",
                "Clue in title: 'Bette Davis Eyes'."),
        ]),
        new("U.S. States & Cities", [
            new(
                "Which U.S. state is nicknamed 'The Peach State' and has Atlanta as its capital?",
                "Ray Charles",
                "Georgia on My Mind",
                "Georgia",
                "Clue in title: 'Georgia on My Mind'."),
            new(
                "Two questions about major Midwest cities:",
                "Journey",
                "Don't Stop Believin'",
                "Detroit; Chicago",
                "Clue in lyrics: 'Just a city boy, born and raised in South Detroit.' Two 4-point sub-questions.",
                Parts: [
                    new("Detroit", 4, Prompt: "Nicknamed 'Motor City', which Michigan city is the birthplace of Motown Records?"),
                    new("Chicago", 4, Prompt: "Which Illinois city on Lake Michigan is nicknamed 'The Windy City'?"),
                ]),
        ]),
        new("Classic Literature", [
            new(
                "In William Shakespeare's tragedy, what are the first names of the two 'star-crossed lovers' from the Montague and Capulet families?",
                "Taylor Swift",
                "Love Story",
                "Romeo and Juliet",
                "Clue in lyrics: 'You were Romeo... Marry me, Juliet.' Two 4-point parts for partial credit.",
                Parts: [new("Romeo", 4), new("Juliet", 4)]),
            new(
                "In Lewis Carroll's 1865 novel 'Alice's Adventures in Wonderland', which pocket-watch-carrying creature does Alice follow down a hole?",
                "Jefferson Airplane",
                "White Rabbit",
                "The White Rabbit",
                "Clue in title: 'White Rabbit' (and lyrics reference Alice and Wonderland). Accept 'White Rabbit'."),
        ]),
        new("Animals & Nature", [
            new(
                "Which large bird of prey is the national bird and national emblem of the United States?",
                "Eagles",
                "Hotel California",
                "Bald eagle",
                "Clue in artist: Eagles. Accept 'Eagle' or 'Bald eagle'."),
            new(
                "What is the largest living species of wild cat, native to Asia and recognized by its dark vertical stripes?",
                "Survivor",
                "Eye of the Tiger",
                "Tiger",
                "Clue in title: 'Eye of the Tiger'."),
        ]),
        new("Food & Drink", [
            new(
                "Which cocktail, traditionally served with a salted rim, combines tequila, orange liqueur, and fresh lime juice?",
                "Jimmy Buffett",
                "Margaritaville",
                "Margarita",
                "Clue in title: 'Margaritaville'."),
            new(
                "Measured on the Scoville scale, what pungent fruits of the genus Capsicum give salsa, curry, and hot sauce their heat?",
                "Red Hot Chili Peppers",
                "Under the Bridge",
                "Chili peppers",
                "Clue in artist: Red Hot Chili Peppers. Accept 'Chili peppers', 'Chiles', or 'Hot peppers'."),
        ]),
        new("Sports", [
            new(
                "In baseball, which outfield position sits between left field and right field and was famously manned by Willie Mays and Ken Griffey Jr.?",
                "John Fogerty",
                "Centerfield",
                "Center field",
                "Clue in title: 'Centerfield'."),
            new(
                "Which New York Yankees Hall of Famer set the Major League Baseball record with a 56-game hitting streak in 1941?",
                "Simon & Garfunkel",
                "Mrs. Robinson",
                "Joe DiMaggio",
                "Clue in lyrics: 'Where have you gone, Joe DiMaggio?' Accept 'DiMaggio'."),
        ]),
        new("Colors & Art", [
            new(
                "In traditional color mixing, what secondary color is produced by blending red and blue?",
                "Prince",
                "Purple Rain",
                "Purple",
                "Clue in title: 'Purple Rain'. Accept 'Violet'."),
            new(
                "Which Dutch Post-Impressionist painter created 'The Starry Night' in 1889 while staying at an asylum in Saint-Rémy-de-Provence?",
                "Don McLean",
                "Vincent",
                "Vincent van Gogh",
                "Clue in title & lyrics: 'Starry, starry night / Paint your palette blue and gray...' Accept 'Van Gogh'."),
        ]),
        new("Weather & Earth", [
            new(
                "What type of rotating tropical cyclone is rated from Category 1 to Category 5 on the Saffir-Simpson scale?",
                "Scorpions",
                "Rock You Like a Hurricane",
                "Hurricane",
                "Clue in title: 'Rock You Like a Hurricane'."),
            new(
                "Because light travels far faster than sound, what booming acoustic shock wave is heard after a flash of lightning?",
                "AC/DC",
                "Thunderstruck",
                "Thunder",
                "Clue in title: 'Thunderstruck'."),
        ]),
        new("American History", [
            new(
                "Who became the 33rd President of the United States in 1945 following the death of Franklin D. Roosevelt?",
                "Billy Joel",
                "We Didn't Start the Fire",
                "Harry S. Truman",
                "Clue in lyrics: opens with 'Harry Truman, Doris Day, Red China, Johnnie Ray...' Accept 'Truman' or 'Harry Truman'."),
            new(
                "Which American civil rights leader was assassinated at the Lorraine Motel in Memphis, Tennessee on April 4, 1968?",
                "U2",
                "Pride (In the Name of Love)",
                "Martin Luther King Jr.",
                "Clue in lyrics: 'Early morning, April 4, shot rings out in the Memphis sky.' Accept 'MLK' or 'Martin Luther King'."),
        ]),
        new("Games & Pastimes", [
            new(
                "In chess, which piece is the most powerful on the board, able to move any number of squares horizontally, vertically, or diagonally?",
                "Queen",
                "Don't Stop Me Now",
                "Queen",
                "Clue in artist: Queen."),
            new(
                "In which popular card game do players compete to build hands such as a full house, flush, or straight?",
                "Lady Gaga",
                "Poker Face",
                "Poker",
                "Clue in title: 'Poker Face'."),
        ]),
        new("Time & Calendar", [
            new(
                "Which month of the year takes its name from the Latin word for 'seven', even though it is the ninth month of the Gregorian calendar?",
                "Earth, Wind & Fire",
                "September",
                "September",
                "Clue in title: 'September' (and chorus: 'Do you remember the 21st night of September?')."),
            new(
                "In English, which day of the week is named after the Norse goddess Frigg?",
                "The Cure",
                "Friday I'm in Love",
                "Friday",
                "Clue in title: 'Friday I'm in Love'."),
        ]),
    ];

    private static readonly DemoFinal[] FinalBank =
    [
        new(
            "Ten quick questions about space and our solar system:",
            "Train",
            "Drops of Jupiter",
            "Mercury, Venus, Earth, Mars, Jupiter, Saturn, Uranus, Neptune, Ganymede, Pluto",
            "Clue in title & lyrics ('Drops of Jupiter', 'Did Venus blow your mind?'). Ten 2-point sub-questions.",
            "Name the first spacecraft to visit Pluto in 2015 (New Horizons)",
            2,
            [
                new("Mercury", 2, Prompt: "Which planet is closest to the Sun?"),
                new("Venus", 2, Prompt: "Which planet is the hottest in the solar system?"),
                new("Earth", 2, Prompt: "Which planet is third from the Sun?"),
                new("Mars", 2, Prompt: "Which planet is home to Olympus Mons?"),
                new("Jupiter", 2, Prompt: "Which planet is the largest in the solar system?"),
                new("Saturn", 2, Prompt: "Which planet is famous for its bright icy ring system?"),
                new("Uranus", 2, Prompt: "Which ice giant rotates on its side?"),
                new("Neptune", 2, Prompt: "Which planet is farthest from the Sun?"),
                new("Ganymede", 2, Prompt: "What is the largest moon in our solar system?"),
                new("Pluto", 2, Prompt: "Which Kuiper Belt object was reclassified as a dwarf planet in 2006?"),
            ]),
        new(
            "Ten quick questions about world geography:",
            "Men at Work",
            "Down Under",
            "Asia, Africa, North America, South America, Antarctica, Europe, Australia, Nile, Amazon, Pacific",
            "Clue in title & lyrics ('I come from a land down under' — Australia). Accept 'Oceania' for Australia.",
            "Name the highest point on Earth above sea level (Mount Everest)",
            2,
            [
                new("Asia", 2, Prompt: "Which continent is the largest by land area?"),
                new("Africa", 2, Prompt: "Which continent has the most countries?"),
                new("North America", 2, Prompt: "On which continent is the Panama Canal's northern entrance?"),
                new("South America", 2, Prompt: "Which continent is home to the Andes Mountains?"),
                new("Antarctica", 2, Prompt: "Which continent has no permanent human population?"),
                new("Europe", 2, Prompt: "Which continent is separated from Asia by the Ural Mountains?"),
                new("Australia", 2, Prompt: "Which continent is also a single country in the Southern Hemisphere?"),
                new("Nile", 2, Prompt: "Which river flows north through Egypt into the Mediterranean Sea?"),
                new("Amazon", 2, Prompt: "Which river carries the largest volume of water on Earth?"),
                new("Pacific", 2, Prompt: "Which ocean is the largest and deepest on Earth?"),
            ]),
        new(
            "Eight quick questions about the Great Lakes and North American waterways:",
            "Gordon Lightfoot",
            "The Wreck of the Edmund Fitzgerald",
            "Superior, Michigan, Huron, Erie, Ontario, St. Lawrence, Mississippi, Niagara Falls",
            "Clue in lyrics: the song names all five Great Lakes. Accept clear approximations on spelling.",
            "Which Great Lake lies entirely within the United States? (Lake Michigan)",
            2,
            [
                new("Superior", 2, Prompt: "Which Great Lake is the largest by surface area?"),
                new("Michigan", 2, Prompt: "Which Great Lake is the only one entirely inside the U.S.?"),
                new("Huron", 2, Prompt: "Which Great Lake has the longest shoreline?"),
                new("Erie", 2, Prompt: "Which Great Lake is the shallowest?"),
                new("Ontario", 2, Prompt: "Which Great Lake is the smallest by surface area?"),
                new("St. Lawrence", 2, Prompt: "Which river drains the Great Lakes into the Atlantic Ocean?"),
                new("Mississippi", 2, Prompt: "Which river flows from Lake Itasca in Minnesota to the Gulf of Mexico?"),
                new("Niagara Falls", 2, Prompt: "What famous waterfalls sit between Lake Erie and Lake Ontario?"),
            ]),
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
    /// <param name="random">
    /// Optional random source to shuffle rounds and pick a final from the question bank. Leave
    /// null for a deterministic night in tests.
    /// </param>
    public static Season CreateDemoSeason(
        DateTimeOffset gameNight,
        Venue? existingVenue = null,
        Random? random = null)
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

        FillContent(game, random);
        AddTeams(season, game, gameNight);

        season.Games.Add(game);

        return season;
    }

    private static void FillContent(Game game, Random? random)
    {
        var regularRounds = game.Rounds
            .Where(r => r.Questions.All(q => q.Kind == QuestionKind.Regular))
            .OrderBy(r => r.Half)
            .ThenBy(r => r.Ordinal)
            .ToList();

        DemoRound[] pool;
        if (random is null)
        {
            pool = RoundBank;
        }
        else
        {
            pool = RoundBank.ToArray();
            random.Shuffle(pool);
        }

        for (var i = 0; i < regularRounds.Count && i < pool.Length; i++)
        {
            var round = regularRounds[i];
            var demoRound = pool[i];

            round.Theme = demoRound.Theme;

            var ordered = round.Questions.OrderBy(q => q.Ordinal).ToList();

            for (var j = 0; j < ordered.Count && j < demoRound.Questions.Length; j++)
            {
                var spec = demoRound.Questions[j];
                var question = ordered[j];

                question.Prompt = spec.Prompt;
                question.ArtistAnswer = spec.Artist;
                question.TitleAnswer = spec.Title;
                question.AnswerText = spec.Answer;
                question.HostNotes = spec.HostNotes;

                if (spec.Parts is { Length: > 0 } parts)
                {
                    for (var k = 0; k < parts.Length; k++)
                    {
                        question.AnswerParts.Add(new AnswerPart
                        {
                            QuestionId = question.Id,
                            Ordinal = k + 1,
                            Prompt = parts[k].Prompt,
                            Text = parts[k].Text,
                            Points = parts[k].Points,
                        });
                    }
                }
            }
        }

        FillFinal(game, random);
    }

    private static void FillFinal(Game game, Random? random)
    {
        var final = game.Rounds
            .SelectMany(r => r.Questions)
            .FirstOrDefault(q => q.Kind == QuestionKind.Final);

        if (final is null)
        {
            return;
        }

        var spec = random is null
            ? FinalBank[0]
            : FinalBank[random.Next(FinalBank.Length)];

        final.Prompt = spec.Prompt;
        final.ArtistAnswer = spec.Artist;
        final.TitleAnswer = spec.Title;
        final.AnswerText = spec.AnswerText;
        final.HostNotes = spec.HostNotes;

        // Scored as a single number by default — see GameBuilder — while AnswerParts holds the
        // individual sub-questions and answers for the TV display and answer key.
        for (var i = 0; i < spec.Parts.Length; i++)
        {
            final.AnswerParts.Add(new AnswerPart
            {
                QuestionId = final.Id,
                Ordinal = i + 1,
                Prompt = spec.Parts[i].Prompt,
                Text = spec.Parts[i].Text,
                Points = spec.Parts[i].Points,
            });
        }

        final.BonusAnswers.Add(new BonusAnswer
        {
            QuestionId = final.Id,
            Text = spec.BonusText,
            Points = spec.BonusPoints,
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
