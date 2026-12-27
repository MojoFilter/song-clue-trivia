namespace SongClue.Core.Entities;

public enum GameStatus
{
    /// <summary>Being authored; questions may be incomplete.</summary>
    Draft = 0,

    /// <summary>Questions locked in, registering teams at the venue.</summary>
    Setup = 1,

    /// <summary>In progress. Scores are not published publicly while Live.</summary>
    Live = 2,

    /// <summary>Finished. Results become publicly visible.</summary>
    Complete = 3,
}

public enum QuestionKind
{
    Regular = 0,

    /// <summary>The end-of-night question, worth double.</summary>
    Final = 1,
}

/// <summary>How the host scores a question.</summary>
public enum ScoringMode
{
    /// <summary>
    /// Credit is broken down: a point for the artist, a point for the song, and the answer
    /// itself — optionally split into individually creditable parts.
    /// </summary>
    Components = 0,

    /// <summary>
    /// One number. The host reads the sheet, decides what it earned, and enters that.
    /// </summary>
    /// <remarks>
    /// The default for the final, because the host varies its structure from week to week and
    /// tracking a breakdown the app can't keep up with is worse than not tracking one. He knows
    /// what a sheet is worth; the app's job is to take the number and add it up correctly. A
    /// DirectTotal question may still carry structured <see cref="AnswerPart"/> rows for display
    /// and answer reveal while being scored as a single number.
    /// </remarks>
    DirectTotal = 1,
}

/// <summary>
/// What the venue monitor is currently showing. Driven entirely by the host console;
/// the display never decides this for itself.
/// </summary>
public enum DisplayScene
{
    /// <summary>Pre-game holding screen. Safe place for a QR code.</summary>
    Welcome = 0,

    /// <summary>Round theme plus the question prompt. No answers.</summary>
    QuestionCard = 1,

    /// <summary>The clue song is playing.</summary>
    NowPlaying = 2,

    /// <summary>Answers revealed while the host reviews them.</summary>
    AnswerReveal = 3,

    /// <summary>Current standings between questions.</summary>
    Standings = 4,

    /// <summary>Halftime.</summary>
    HalfBreak = 5,

    /// <summary>Final results. Safe place for a QR code.</summary>
    FinalResults = 6,
}
