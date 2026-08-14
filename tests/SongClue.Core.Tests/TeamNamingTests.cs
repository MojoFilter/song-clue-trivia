using SongClue.Core.Teams;

namespace SongClue.Core.Tests;

public class NormalizeTests
{
    [Theory]
    [InlineData("Quiz Khalifa", "quiz khalifa")]
    [InlineData("QUIZ KHALIFA", "quiz khalifa")]
    [InlineData("  Quiz   Khalifa  ", "quiz khalifa")]
    [InlineData("Quiz-Khalifa", "quiz khalifa")]
    [InlineData("Quiz Khalifa!!!", "quiz khalifa")]
    [InlineData("Les Quizérables", "les quizerables")]
    [InlineData("E=MC Hammer", "e mc hammer")]
    public void Names_reduce_to_a_comparable_form(string input, string expected)
    {
        Assert.Equal(expected, TeamNaming.Normalize(input));
    }

    [Theory]
    [InlineData("The Quiz Khalifa", "quiz khalifa")]
    [InlineData("the smartinis", "smartinis")]
    public void A_leading_article_is_dropped(string input, string expected)
    {
        // Teams are inconsistent about "The" week to week; it's always the same table.
        Assert.Equal(expected, TeamNaming.Normalize(input));
    }

    [Fact]
    public void Theme_is_not_mistaken_for_a_leading_article()
    {
        Assert.Equal("theme park heroes", TeamNaming.Normalize("Theme Park Heroes"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("!!!")]
    public void Nothing_meaningful_normalizes_to_empty(string? input)
    {
        Assert.Equal(string.Empty, TeamNaming.Normalize(input));
    }

    [Fact]
    public void Same_team_matching_ignores_case_punctuation_and_articles()
    {
        Assert.True(TeamNaming.IsSameTeam("The Quiz Khalifa", "quiz khalifa!"));
        Assert.False(TeamNaming.IsSameTeam("Quiz Khalifa", "Quiz Wiz"));
    }

    [Fact]
    public void Two_empty_names_are_not_the_same_team()
    {
        // Otherwise every blank registration would collapse onto one team row.
        Assert.False(TeamNaming.IsSameTeam("", ""));
        Assert.False(TeamNaming.IsSameTeam(null, null));
    }
}

public class RankMatchesTests
{
    private static readonly string[] Season =
    [
        "Quiz Khalifa",
        "Quizteama Aguilera",
        "Sofa King Smart",
        "Trivia Newton John",
        "Les Quizérables",
        "The Smartinis",
    ];

    [Fact]
    public void An_exact_match_ranks_first()
    {
        var matches = TeamNaming.RankMatches("sofa king smart", Season);

        Assert.Equal("Sofa King Smart", matches[0].Name);
        Assert.Equal(TeamMatchKind.Exact, matches[0].Kind);
    }

    [Fact]
    public void A_prefix_finds_the_team_after_a_few_characters()
    {
        // This is the registration path that has to work in about three seconds.
        var matches = TeamNaming.RankMatches("quiz k", Season);

        Assert.Equal("Quiz Khalifa", matches[0].Name);
        Assert.Equal(TeamMatchKind.Prefix, matches[0].Kind);
    }

    [Fact]
    public void Shorter_prefix_matches_rank_above_longer_ones()
    {
        var matches = TeamNaming.RankMatches("quiz", Season);

        Assert.Equal("Quiz Khalifa", matches[0].Name);
        Assert.Contains("Quizteama Aguilera", matches.Select(m => m.Name));
    }

    [Fact]
    public void A_leading_article_does_not_hide_a_team()
    {
        var matches = TeamNaming.RankMatches("smartinis", Season);

        Assert.Equal("The Smartinis", matches[0].Name);
    }

    [Fact]
    public void A_typo_still_surfaces_the_right_team()
    {
        // "Quizteema" for "Quizteama" — one transposed vowel, typed at speed.
        var matches = TeamNaming.RankMatches("quizteema aguilera", Season);

        Assert.Equal("Quizteama Aguilera", matches[0].Name);
    }

    [Fact]
    public void Accents_do_not_have_to_be_typed()
    {
        var matches = TeamNaming.RankMatches("les quizerables", Season);

        Assert.Equal("Les Quizérables", matches[0].Name);
        Assert.Equal(TeamMatchKind.Exact, matches[0].Kind);
    }

    [Fact]
    public void A_word_from_the_middle_of_the_name_matches()
    {
        var matches = TeamNaming.RankMatches("newton", Season);

        Assert.Equal("Trivia Newton John", matches[0].Name);
    }

    [Fact]
    public void A_genuinely_new_team_matches_nothing()
    {
        Assert.Empty(TeamNaming.RankMatches("Beer Pressure", Season));
    }

    [Fact]
    public void Short_names_are_held_to_a_stricter_tolerance()
    {
        // One typo per five characters, so a 3-letter name can't fuzzily match everything.
        Assert.Empty(TeamNaming.RankMatches("xyz", ["abc", "def"]));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_query_suggests_nothing(string? input)
    {
        Assert.Empty(TeamNaming.RankMatches(input, Season));
    }

    [Fact]
    public void The_suggestion_list_is_capped()
    {
        var many = Enumerable.Range(1, 50).Select(i => $"Quiz Team {i}").ToArray();

        Assert.Equal(3, TeamNaming.RankMatches("quiz", many, limit: 3).Count);
    }

    [Fact]
    public void Results_are_returned_with_their_original_spelling_for_display()
    {
        var matches = TeamNaming.RankMatches("the smartinis", Season);

        Assert.Equal("The Smartinis", matches[0].Name);
    }
}
