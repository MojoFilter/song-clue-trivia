using SongClue.Core.Games;

namespace SongClue.Core.Tests;

public class DisplayCodeTests
{
    private const string Confusable = "01OILU";

    [Fact]
    public void A_code_is_eight_characters()
    {
        Assert.Equal(8, DisplayCode.New().Length);
    }

    [Fact]
    public void Codes_avoid_every_character_that_could_be_misread()
    {
        // The code gets typed on a TV remote from across a room, so 0/O, 1/I/L and U are out.
        var codes = string.Concat(Enumerable.Range(0, 200).Select(_ => DisplayCode.New()));

        Assert.DoesNotContain(codes, ch => Confusable.Contains(ch));
        Assert.All(codes, ch => Assert.True(char.IsAsciiLetterUpper(ch) || char.IsAsciiDigit(ch)));
    }

    [Fact]
    public void Codes_do_not_repeat()
    {
        // Not a strict guarantee, but a generator returning duplicates at this rate would mean
        // it isn't random at all — which is exactly the bug worth catching.
        var codes = Enumerable.Range(0, 500).Select(_ => DisplayCode.New()).ToList();

        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    [Theory]
    [InlineData("6wvzxvwd", "6WVZXVWD")]
    [InlineData("6WVZ XVWD", "6WVZXVWD")]
    [InlineData("6wvz-xvwd", "6WVZXVWD")]
    [InlineData("  6WVZXVWD  ", "6WVZXVWD")]
    public void Typed_codes_are_cleaned_up(string input, string expected)
    {
        Assert.Equal(expected, DisplayCode.Normalize(input));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("---")]
    public void Nothing_usable_normalizes_to_empty(string? input)
    {
        Assert.Equal(string.Empty, DisplayCode.Normalize(input));
    }

    [Fact]
    public void Confusable_characters_are_dropped_rather_than_guessed()
    {
        // Silently rewriting an "O" to some valid character could resolve to a different game's
        // display. Dropping it fails the lookup instead, which is the safe outcome.
        Assert.Equal(string.Empty, DisplayCode.Normalize(Confusable));
    }

    [Fact]
    public void A_generated_code_survives_a_normalize_round_trip()
    {
        for (var i = 0; i < 100; i++)
        {
            var code = DisplayCode.New();

            Assert.Equal(code, DisplayCode.Normalize(code));
        }
    }
}
