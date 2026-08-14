namespace SongClue.Core.Entities;

/// <summary>
/// A run of games (~8) at one venue, over which team scores accumulate toward a season winner.
/// </summary>
/// <remarks>
/// A season belongs to a single venue, and several seasons run concurrently at different venues.
/// That makes the venue — not the calendar — the thing that separates one competition from
/// another: each has its own teams, its own leaderboard, and its own prize at the end. Teams are
/// scoped to the season (see <see cref="Team"/>), so a team at one pub is a distinct entity from a
/// same-named team at another, which is what keeps the two leaderboards honest.
/// </remarks>
public class Season
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The venue this season runs at. Every game in the season is played here — games do not
    /// carry their own venue, so there is nothing that can disagree with this.
    /// </summary>
    public Guid? VenueId { get; set; }

    public Venue? Venue { get; set; }

    /// <summary>URL segment for the public leaderboard at <c>/s/{slug}</c>.</summary>
    public string Slug { get; set; } = string.Empty;

    public DateOnly StartsOn { get; set; }

    public DateOnly? EndsOn { get; set; }

    /// <summary>Planned number of games. Informational — standings sum whatever games exist.</summary>
    public int GameCount { get; set; } = 8;

    public bool IsActive { get; set; }

    public string? PrizeNotes { get; set; }

    /// <summary>Point defaults applied to new regular questions in this season.</summary>
    public ScoringTemplate RegularDefaults { get; set; } = ScoringTemplate.Regular();

    /// <summary>Point defaults applied to new final questions in this season.</summary>
    public ScoringTemplate FinalDefaults { get; set; } = ScoringTemplate.Final();

    public List<Game> Games { get; set; } = [];

    public List<Team> Teams { get; set; } = [];
}
