namespace SongClue.Core.Entities;

/// <summary>
/// A team's participation in one game. Separate from <see cref="Team"/> because head count
/// varies week to week and a team may skip a night without losing its season identity.
/// </summary>
public class GameTeam
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid GameId { get; set; }

    public Game? Game { get; set; }

    public Guid TeamId { get; set; }

    public Team? Team { get; set; }

    public int PlayerCount { get; set; } = 1;

    public DateTimeOffset JoinedAtUtc { get; set; }

    /// <summary>
    /// Registration order. Used as a stable tiebreaker so the standings board never
    /// reshuffles equal-scoring teams between renders.
    /// </summary>
    public int RegistrationOrder { get; set; }

    public List<Response> Responses { get; set; } = [];
}
