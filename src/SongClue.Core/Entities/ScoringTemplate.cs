namespace SongClue.Core.Entities;

/// <summary>
/// Default point values applied to newly created questions. Stored as an owned type on
/// <see cref="Season"/> so a season can carry its own house rules, and so changing the
/// template never retroactively alters questions already authored or scored.
/// </summary>
/// <remarks>
/// Points deliberately live on each <see cref="Question"/> rather than as constants. The
/// regular-question split (1 artist / 1 title / 8 answer = 10) is well established, but the
/// 20-point final's internal split is not yet confirmed with the host. Keeping points as data
/// means the app is correct either way, and it also absorbs ad-hoc bonuses.
/// </remarks>
public class ScoringTemplate
{
    public int ArtistPoints { get; set; }

    public int TitlePoints { get; set; }

    /// <summary>
    /// Points for the answer itself when the question has no <see cref="AnswerPart"/> rows.
    /// When parts exist, the answer's maximum is the sum of the parts instead.
    /// </summary>
    public int AnswerPoints { get; set; }

    /// <summary>Awarded to the first team turning in a fully correct sheet.</summary>
    public int FirstCorrectBonusPoints { get; set; }

    public int Total => ArtistPoints + TitlePoints + AnswerPoints;

    /// <summary>Regular question: 1 + 1 + 8 = 10, plus 1 for first all-correct.</summary>
    public static ScoringTemplate Regular() => new()
    {
        ArtistPoints = 1,
        TitlePoints = 1,
        AnswerPoints = 8,
        FirstCorrectBonusPoints = 1,
    };

    /// <summary>
    /// Final question: 20 total. Defaults to 1 + 1 + 18 so the headline total is right;
    /// the real split is an open question for the host and is editable per question.
    /// </summary>
    public static ScoringTemplate Final() => new()
    {
        ArtistPoints = 1,
        TitlePoints = 1,
        AnswerPoints = 18,
        FirstCorrectBonusPoints = 1,
    };

    public ScoringTemplate Clone() => new()
    {
        ArtistPoints = ArtistPoints,
        TitlePoints = TitlePoints,
        AnswerPoints = AnswerPoints,
        FirstCorrectBonusPoints = FirstCorrectBonusPoints,
    };
}
