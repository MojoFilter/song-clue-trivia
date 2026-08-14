namespace SongClue.Core.Entities;

public class Venue
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public string Name { get; set; } = string.Empty;

    public string? City { get; set; }

    /// <summary>Practical notes for the host: PA setup, monitor location, wifi password.</summary>
    public string? Notes { get; set; }

    /// <summary>
    /// Seasons run at this venue. Each venue has its own competition with its own teams, its own
    /// leaderboard, and its own prizes, and several run concurrently across venues.
    /// </summary>
    public List<Season> Seasons { get; set; } = [];
}
