namespace SongClue.Core.Entities;

/// <summary>
/// One individually creditable piece of a multi-part question — either an answer item under a
/// shared <see cref="Question.Prompt"/>, or an individual sub-question with its own
/// <see cref="Prompt"/> and answer sharing the question's clue song.
/// </summary>
/// <remarks>
/// Under <see cref="ScoringMode.Components"/>, the parts' point total <em>is</em> the answer's
/// maximum. Under <see cref="ScoringMode.DirectTotal"/>, parts are still preserved for display
/// and answer reveal while the host enters one total score.
/// </remarks>
public class AnswerPart
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid QuestionId { get; set; }

    public Question? Question { get; set; }

    /// <summary>Position in the list, 1-based. Drives the numbered items on the display.</summary>
    public int Ordinal { get; set; }

    /// <summary>
    /// Optional individual sub-question prompt. When null or blank, this part is an answer item
    /// under <see cref="Question.Prompt"/>.
    /// </summary>
    public string? Prompt { get; set; }

    public string Text { get; set; } = string.Empty;

    public int Points { get; set; } = 1;

    public List<ResponsePart> ResponseParts { get; set; } = [];
}
