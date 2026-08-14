namespace SongClue.Core.Entities;

/// <summary>
/// One individually creditable piece of a multi-part answer — the eight answers of the
/// final question, or the parts of a regular question that earns partial credit.
/// </summary>
/// <remarks>
/// When a question has parts, their point total <em>is</em> the answer's maximum. Deriving
/// it this way rather than storing it separately makes an authoring mismatch impossible.
/// </remarks>
public class AnswerPart
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid QuestionId { get; set; }

    public Question? Question { get; set; }

    /// <summary>Position in the answer list, 1-based. Drives the numbered blanks on the display.</summary>
    public int Ordinal { get; set; }

    public string Text { get; set; } = string.Empty;

    public int Points { get; set; } = 1;

    public List<ResponsePart> ResponseParts { get; set; } = [];
}
