namespace SongClue.Core.Entities;

/// <summary>
/// A team identity scoped to a season, so points accumulate across the season's games.
/// </summary>
/// <remarks>
/// <see cref="NormalizedName"/> exists so registration can match a returning team by
/// type-ahead. Without it, "Quizzy McGuire" and "Quizzie Mcguire" become two rows and the
/// team's season points silently split in half.
/// </remarks>
public class Team
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid SeasonId { get; set; }

    public Season? Season { get; set; }

    /// <summary>As the team wrote it. This is what gets displayed.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Case- and punctuation-insensitive form used for matching. See <c>TeamNaming</c>.</summary>
    public string NormalizedName { get; set; } = string.Empty;

    /// <summary>Optional accent colour, used to make the standings board scannable.</summary>
    public string? Color { get; set; }

    public string? Notes { get; set; }

    public List<GameTeam> GameTeams { get; set; } = [];
}
