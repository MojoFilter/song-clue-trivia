using System.Globalization;
using System.Text;

namespace SongClue.Core.Teams;

/// <summary>
/// Team name normalisation and matching, so a returning team re-links to its season identity
/// instead of forking into a second row and splitting its accumulated points in half.
/// </summary>
public static class TeamNaming
{
    /// <summary>
    /// Collapses a team name to a comparable form: accents stripped, punctuation dropped,
    /// whitespace collapsed, lower-cased, and a leading "the" removed.
    /// </summary>
    /// <remarks>
    /// The leading-article rule is deliberate. Teams are inconsistent about it week to week,
    /// and "Quiz Khalifa" / "The Quiz Khalifa" are always the same table.
    /// </remarks>
    public static string Normalize(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return string.Empty;
        }

        var decomposed = name.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var lastWasSpace = true; // leading whitespace is never emitted

        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
            {
                continue; // an accent on a letter we already kept
            }

            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(char.ToLowerInvariant(ch));
                lastWasSpace = false;
            }
            else if (!lastWasSpace)
            {
                // Any run of punctuation or whitespace becomes a single separator.
                builder.Append(' ');
                lastWasSpace = true;
            }
        }

        var result = builder.ToString().Trim().Normalize(NormalizationForm.FormC);

        return result.StartsWith("the ", StringComparison.Ordinal) ? result[4..] : result;
    }

    /// <summary>Whether two names refer to the same team for registration purposes.</summary>
    public static bool IsSameTeam(string? left, string? right)
    {
        var normalizedLeft = Normalize(left);

        return normalizedLeft.Length > 0 && normalizedLeft == Normalize(right);
    }

    /// <summary>
    /// Ranks known team names against what the host is typing, best first, for the
    /// registration type-ahead. Exact normalised matches rank above prefix matches, which
    /// rank above near-misses.
    /// </summary>
    /// <param name="input">The partial name being typed.</param>
    /// <param name="candidates">Known team names, typically every team in the season.</param>
    /// <param name="limit">Maximum suggestions to return.</param>
    public static List<TeamNameMatch> RankMatches(
        string? input,
        IEnumerable<string> candidates,
        int limit = 6)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        var needle = Normalize(input);

        if (needle.Length == 0)
        {
            return [];
        }

        // Allow roughly one typo per five characters, so short names stay strict.
        var tolerance = Math.Max(1, needle.Length / 5);

        return candidates
            .Select(candidate => Score(needle, candidate, tolerance))
            .Where(match => match is not null)
            .Select(match => match!)
            .OrderBy(match => match.Kind)
            .ThenBy(match => match.Distance)
            .ThenBy(match => match.Name.Length)
            .ThenBy(match => match.Name, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .ToList();
    }

    private static TeamNameMatch? Score(string needle, string candidate, int tolerance)
    {
        var hay = Normalize(candidate);

        if (hay.Length == 0)
        {
            return null;
        }

        if (hay == needle)
        {
            return new TeamNameMatch(candidate, TeamMatchKind.Exact, 0);
        }

        if (hay.StartsWith(needle, StringComparison.Ordinal))
        {
            return new TeamNameMatch(candidate, TeamMatchKind.Prefix, hay.Length - needle.Length);
        }

        if (hay.Contains(needle, StringComparison.Ordinal))
        {
            return new TeamNameMatch(candidate, TeamMatchKind.Contains, hay.Length - needle.Length);
        }

        var distance = EditDistance(needle, hay, tolerance);

        return distance <= tolerance
            ? new TeamNameMatch(candidate, TeamMatchKind.Fuzzy, distance)
            : null;
    }

    /// <summary>
    /// Levenshtein distance, abandoning early once every possibility exceeds
    /// <paramref name="tolerance"/>. Bounded work per candidate keeps the type-ahead
    /// responsive while the host types.
    /// </summary>
    private static int EditDistance(string a, string b, int tolerance)
    {
        if (Math.Abs(a.Length - b.Length) > tolerance)
        {
            return tolerance + 1;
        }

        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];

        for (var j = 0; j <= b.Length; j++)
        {
            previous[j] = j;
        }

        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            var rowBest = current[0];

            for (var j = 1; j <= b.Length; j++)
            {
                var substitution = previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1);
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), substitution);
                rowBest = Math.Min(rowBest, current[j]);
            }

            if (rowBest > tolerance)
            {
                return tolerance + 1;
            }

            (previous, current) = (current, previous);
        }

        return previous[b.Length];
    }
}

/// <summary>How closely a known team name matched what was typed. Lower sorts first.</summary>
public enum TeamMatchKind
{
    Exact = 0,
    Prefix = 1,
    Contains = 2,
    Fuzzy = 3,
}

/// <param name="Name">The team's name as originally stored, for display.</param>
/// <param name="Distance">Characters of slack — lower is a tighter match.</param>
public sealed record TeamNameMatch(string Name, TeamMatchKind Kind, int Distance);
