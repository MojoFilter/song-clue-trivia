namespace SongClue.Core.Games;

/// <summary>One round's position and size within a game.</summary>
public sealed record RoundShape(int Half, int Ordinal, int QuestionCount);

/// <summary>
/// The skeleton of a night: how many rounds in each half and how many questions in each.
/// Used both to scaffold a new game for authoring and to build demo games.
/// </summary>
/// <remarks>
/// This is data rather than hard-coded structure because the second half's shape is not yet
/// confirmed. The host described the first half precisely — 5 rounds of 2 questions — but only
/// said the second half has "4 rounds of regular questions". <see cref="Standard"/> assumes 2
/// questions there as well, by parallel with the first half. If that turns out to be wrong,
/// this one property is the only thing that changes.
/// </remarks>
public sealed record GameShape(IReadOnlyList<RoundShape> Rounds, bool HasFinal)
{
    /// <summary>
    /// The house format: 5 rounds of 2 in the first half, 4 rounds of 2 in the second, then
    /// the final. 18 regular questions plus a final worth double.
    /// </summary>
    public static GameShape Standard { get; } = new(
        [
            new RoundShape(Half: 1, Ordinal: 1, QuestionCount: 2),
            new RoundShape(Half: 1, Ordinal: 2, QuestionCount: 2),
            new RoundShape(Half: 1, Ordinal: 3, QuestionCount: 2),
            new RoundShape(Half: 1, Ordinal: 4, QuestionCount: 2),
            new RoundShape(Half: 1, Ordinal: 5, QuestionCount: 2),
            new RoundShape(Half: 2, Ordinal: 1, QuestionCount: 2),
            new RoundShape(Half: 2, Ordinal: 2, QuestionCount: 2),
            new RoundShape(Half: 2, Ordinal: 3, QuestionCount: 2),
            new RoundShape(Half: 2, Ordinal: 4, QuestionCount: 2),
        ],
        HasFinal: true);

    /// <summary>Total questions including the final.</summary>
    public int QuestionCount => Rounds.Sum(r => r.QuestionCount) + (HasFinal ? 1 : 0);

    /// <summary>
    /// A shorter night, for a venue that runs a compressed set or for a quick practice run.
    /// </summary>
    public static GameShape Short { get; } = new(
        [
            new RoundShape(Half: 1, Ordinal: 1, QuestionCount: 2),
            new RoundShape(Half: 1, Ordinal: 2, QuestionCount: 2),
            new RoundShape(Half: 2, Ordinal: 1, QuestionCount: 2),
        ],
        HasFinal: true);
}
