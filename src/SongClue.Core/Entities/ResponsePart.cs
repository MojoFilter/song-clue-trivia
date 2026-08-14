namespace SongClue.Core.Entities;

/// <summary>
/// Whether a team got one specific part of a multi-part answer. Only present for questions
/// that define <see cref="AnswerPart"/> rows.
/// </summary>
public class ResponsePart
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid ResponseId { get; set; }

    public Response? Response { get; set; }

    public Guid AnswerPartId { get; set; }

    public AnswerPart? AnswerPart { get; set; }

    public bool IsCorrect { get; set; }
}
