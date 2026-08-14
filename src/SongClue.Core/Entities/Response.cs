namespace SongClue.Core.Entities;

/// <summary>
/// What one team earned on one question. Written the moment the host taps, never buffered
/// in the UI — this is what makes a mid-game disconnect survivable.
/// </summary>
public class Response
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid QuestionId { get; set; }

    public Question? Question { get; set; }

    public Guid GameTeamId { get; set; }

    public GameTeam? GameTeam { get; set; }

    public bool GotArtist { get; set; }

    public bool GotTitle { get; set; }

    /// <summary>
    /// Answer credit, used only when the question has no <see cref="AnswerPart"/> rows.
    /// When it does, <see cref="ResponseParts"/> is authoritative.
    /// </summary>
    public int AnswerPointsAwarded { get; set; }

    /// <summary>Points from ad-hoc <see cref="BonusAnswer"/> items the team got.</summary>
    public int BonusPointsAwarded { get; set; }

    /// <summary>
    /// Whether this team takes the first-all-correct bonus. Stored rather than derived at
    /// read time: the host scores from a physical stack of sheets and may score out of
    /// order, so he needs to be able to override the app's suggestion.
    /// </summary>
    public bool IsFirstCorrect { get; set; }

    /// <summary>
    /// Team didn't turn in a sheet. Distinct from scoring zero, and it keeps a missing team
    /// from blocking progress through the stack.
    /// </summary>
    public bool NotSubmitted { get; set; }

    /// <summary>
    /// Monotonic order in which the host scored this question, 1-based. This is what lets
    /// the app suggest who was first without the host having to remember.
    /// </summary>
    public int ScoredSequence { get; set; }

    public DateTimeOffset ScoredAtUtc { get; set; }

    public List<ResponsePart> ResponseParts { get; set; } = [];
}
