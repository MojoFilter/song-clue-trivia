namespace SongClue.Core.Entities;

/// <summary>
/// One question: the host reads the prompt, plays a clue song, and teams answer on paper.
/// Credit is split between naming the artist, naming the song, and the answer itself.
/// </summary>
public class Question
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid RoundId { get; set; }

    public Round? Round { get; set; }

    /// <summary>Position within the round, 1-based.</summary>
    public int Ordinal { get; set; }

    public QuestionKind Kind { get; set; } = QuestionKind.Regular;

    /// <summary>
    /// Whether credit is broken down or entered as a single number. See <see cref="ScoringMode"/>.
    /// </summary>
    public ScoringMode ScoringMode { get; set; } = ScoringMode.Components;

    /// <summary>What the host reads aloud, and what the monitor shows.</summary>
    public string Prompt { get; set; } = string.Empty;

    // ---- The clue song's own identity, worth a point each.

    public string? ArtistAnswer { get; set; }

    public string? TitleAnswer { get; set; }

    /// <summary>
    /// The answer as the host reads it back. For multi-part questions this is a summary;
    /// <see cref="AnswerParts"/> carries the individually creditable pieces.
    /// </summary>
    public string? AnswerText { get; set; }

    /// <summary>Host-only reminders: acceptable alternates, pronunciation, common wrong answers.</summary>
    public string? HostNotes { get; set; }

    // ---- Points as data, not constants. See ScoringTemplate for why.

    public int ArtistPoints { get; set; } = 1;

    public int TitlePoints { get; set; } = 1;

    /// <summary>
    /// Answer credit when <see cref="AnswerParts"/> is empty. When parts exist they are
    /// authoritative and this value is ignored — see <c>ScoreRules.MaxAnswerPoints</c>.
    /// </summary>
    /// <remarks>
    /// Under <see cref="ScoringMode.DirectTotal"/> this is the question's whole value, with
    /// <see cref="ArtistPoints"/> and <see cref="TitlePoints"/> at zero and no parts.
    /// </remarks>
    public int AnswerPoints { get; set; } = 8;

    public bool AllowsFirstCorrectBonus { get; set; } = true;

    public int FirstCorrectBonusPoints { get; set; } = 1;

    // ---- Clue audio. Nullable throughout: whether the host plays clues from his own phone
    // ---- or from this app is still unresolved, so the question screen must work with neither.

    public Guid? AudioClipId { get; set; }

    public AudioClip? AudioClip { get; set; }

    /// <summary>Offset into the clip where the clue starts, if he cues a specific spot.</summary>
    public int? ClipStartMs { get; set; }

    public int? ClipEndMs { get; set; }

    public List<AnswerPart> AnswerParts { get; set; } = [];

    public List<BonusAnswer> BonusAnswers { get; set; } = [];

    public List<Response> Responses { get; set; } = [];
}
