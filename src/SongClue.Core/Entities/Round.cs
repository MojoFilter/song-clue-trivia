namespace SongClue.Core.Entities;

/// <summary>
/// A themed group of questions. First half: 5 rounds of 2 questions each. Second half:
/// 4 rounds of regular questions plus a round holding the final.
/// </summary>
public class Round
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid GameId { get; set; }

    public Game? Game { get; set; }

    /// <summary>1 or 2.</summary>
    public int Half { get; set; }

    /// <summary>Position within the half, 1-based.</summary>
    public int Ordinal { get; set; }

    /// <summary>The thread connecting this round's questions. Shown on the venue monitor.</summary>
    public string Theme { get; set; } = string.Empty;

    /// <summary>
    /// Some themes are themselves part of the puzzle. When false, the display shows a
    /// placeholder until the host reveals it.
    /// </summary>
    public bool RevealThemeUpFront { get; set; } = true;

    public List<Question> Questions { get; set; } = [];
}
