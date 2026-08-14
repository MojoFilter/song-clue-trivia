namespace SongClue.Core.Entities;

/// <summary>
/// Extra credit the host occasionally tacks onto a question on the night. Deliberately
/// excluded from the "all correct" test, so adding one mid-game never moves the goalposts
/// for the first-correct bonus.
/// </summary>
public class BonusAnswer
{
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public Guid QuestionId { get; set; }

    public Question? Question { get; set; }

    public string Text { get; set; } = string.Empty;

    public int Points { get; set; } = 1;
}
