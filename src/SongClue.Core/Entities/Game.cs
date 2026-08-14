using System.ComponentModel.DataAnnotations.Schema;

namespace SongClue.Core.Entities;

/// <summary>
/// One night of trivia at one venue: two halves, ten scored questions plus a final.
/// </summary>
public class Game
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid SeasonId { get; set; }

    public Season? Season { get; set; }

    /// <summary>
    /// Where this game is played, which is always the season's venue.
    /// </summary>
    /// <remarks>
    /// Not a column. A season belongs to one venue, so storing it again per game would only create
    /// something that can drift out of step with it. Requires <c>Season.Venue</c> to be loaded.
    /// </remarks>
    [NotMapped]
    public Venue? Venue => Season?.Venue;

    public DateTimeOffset ScheduledFor { get; set; }

    public GameStatus Status { get; set; } = GameStatus.Draft;

    /// <summary>Seeded sample data for practice runs; excluded from season standings.</summary>
    public bool IsDemo { get; set; }

    // ---- Live state. Persisted rather than held in a Blazor circuit, so a dropped
    // ---- connection on either the host device or the venue monitor loses nothing.

    public Guid? CurrentQuestionId { get; set; }

    public Question? CurrentQuestion { get; set; }

    public DisplayScene DisplayScene { get; set; } = DisplayScene.Welcome;

    /// <summary>
    /// Bumped on every host action. The display compares it to decide whether to re-read,
    /// which keeps recovery correct even if a broadcast is missed during a reconnect.
    /// </summary>
    public int StateVersion { get; set; }

    public DateTimeOffset? StartedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    /// <summary>
    /// Read-only code addressing this game's venue display. Lets a TV or tablet join without
    /// credentials while making it impossible for that URL to mutate anything.
    /// </summary>
    /// <remarks>Short and unambiguous because it gets typed on a TV remote — see <c>DisplayCode</c>.</remarks>
    public string DisplayToken { get; set; } = Games.DisplayCode.New();

    public List<Round> Rounds { get; set; } = [];

    public List<GameTeam> GameTeams { get; set; } = [];
}
