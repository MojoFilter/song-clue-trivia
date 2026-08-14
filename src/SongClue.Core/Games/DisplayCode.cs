using System.Security.Cryptography;

namespace SongClue.Core.Games;

/// <summary>
/// Generates the short code that addresses a game's venue display.
/// </summary>
/// <remarks>
/// A GUID would be the obvious choice and the wrong one: this code gets typed into a smart TV or
/// a Fire Stick using an on-screen keyboard and a directional remote, so length and ambiguity
/// both hurt. Eight characters from an alphabet with no look-alike glyphs keeps it typeable while
/// still leaving about 10^12 combinations — far beyond guessing for a read-only URL that exposes
/// nothing but tonight's scores.
/// </remarks>
public static class DisplayCode
{
    /// <summary>
    /// Crockford-style alphabet: no 0/O, no 1/I/L, no U. Removes every pair a person could
    /// misread off a screen or mistype on a remote.
    /// </summary>
    private const string Alphabet = "23456789ABCDEFGHJKMNPQRSTVWXYZ";

    private const int Length = 8;

    public static string New() => RandomNumberGenerator.GetString(Alphabet, Length);

    /// <summary>
    /// Cleans up a hand-typed code: upper-cases and drops anything not in the alphabet, so
    /// spaces, dashes, and stray punctuation from a remote keyboard don't cause a miss.
    /// </summary>
    /// <remarks>
    /// No look-alike remapping. Both halves of every confusable pair are excluded from the
    /// alphabet, so a typed "O" or "I" has no character it could have been meant to be —
    /// silently rewriting it to a valid one would risk resolving to the wrong game's display.
    /// Dropping it fails the lookup instead, which is the safe outcome.
    /// </remarks>
    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        return new string(input
            .Select(char.ToUpperInvariant)
            .Where(ch => Alphabet.Contains(ch, StringComparison.Ordinal))
            .ToArray());
    }
}
