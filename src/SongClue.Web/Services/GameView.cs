using SongClue.Core.Entities;
using SongClue.Core.Scoring;

namespace SongClue.Web.Services;

/// <summary>
/// A read-only projection of a loaded game, with the derived lookups the host screens need.
/// </summary>
/// <remarks>
/// This is a render cache, not state. It is rebuilt from the database on every change
/// notification and on every reconnect, which is what keeps the "no game state in the circuit"
/// rule intact while still letting the UI render without a query per row.
/// </remarks>
public sealed class GameView
{
    private readonly Dictionary<(Guid QuestionId, Guid GameTeamId), Response> _responses;
    private readonly Dictionary<Guid, int> _positionById;

    public GameView(Game game)
    {
        ArgumentNullException.ThrowIfNull(game);

        Game = game;

        Rounds = game.Rounds
            .OrderBy(r => r.Half)
            .ThenBy(r => r.Ordinal)
            .ToList();

        Questions = Rounds
            .SelectMany(r => r.Questions.OrderBy(q => q.Ordinal))
            .ToList();

        QuestionsById = Questions.ToDictionary(q => q.Id);

        // Precomputed so the play-order lookups below don't rebuild a list per render.
        _positionById = Questions
            .Select((q, index) => (q.Id, index))
            .ToDictionary(x => x.Id, x => x.index);

        RoundByQuestionId = Rounds
            .SelectMany(r => r.Questions.Select(q => (q.Id, Round: r)))
            .ToDictionary(x => x.Id, x => x.Round);

        Teams = game.GameTeams
            .OrderBy(gt => gt.RegistrationOrder)
            .ToList();

        _responses = Teams
            .SelectMany(gt => gt.Responses)
            .GroupBy(r => (r.QuestionId, r.GameTeamId))
            .ToDictionary(g => g.Key, g => g.First());

        Standings = Core.Scoring.Standings.ForGame(game.GameTeams, QuestionsById);
    }

    public Game Game { get; }

    public IReadOnlyList<Round> Rounds { get; }

    /// <summary>Every question in play order, the final last.</summary>
    public IReadOnlyList<Question> Questions { get; }

    public IReadOnlyDictionary<Guid, Question> QuestionsById { get; }

    public IReadOnlyDictionary<Guid, Round> RoundByQuestionId { get; }

    public IReadOnlyList<GameTeam> Teams { get; }

    public IReadOnlyList<TeamGameScore> Standings { get; }

    public Question? Current => Game.CurrentQuestionId is { } id && QuestionsById.TryGetValue(id, out var q)
        ? q
        : null;

    public Round? CurrentRound => Current is null ? null : RoundByQuestionId[Current.Id];

    /// <summary>1-based position of the current question in the night, or 0 if none is live.</summary>
    public int CurrentNumber => Current is null ? 0 : _positionById[Current.Id] + 1;

    public Question? NextQuestion => StepFrom(1);

    public Question? PreviousQuestion => StepFrom(-1);

    private Question? StepFrom(int delta)
    {
        if (Current is null)
        {
            // Nothing live yet: stepping forward starts the night, stepping back does nothing.
            return delta > 0 ? Questions.FirstOrDefault() : null;
        }

        var index = _positionById[Current.Id] + delta;

        return index >= 0 && index < Questions.Count ? Questions[index] : null;
    }

    public Response? ResponseFor(Guid questionId, Guid gameTeamId) =>
        _responses.GetValueOrDefault((questionId, gameTeamId));

    /// <summary>Teams with no response yet on this question — the stack still to work through.</summary>
    public List<GameTeam> UnscoredOn(Guid questionId) =>
        Teams.Where(gt => ResponseFor(questionId, gt.Id) is null).ToList();

    public int ScoredCountOn(Guid questionId) =>
        Teams.Count(gt => ResponseFor(questionId, gt.Id) is not null);

    /// <summary>Which team currently holds the first-all-correct bonus on this question.</summary>
    public GameTeam? FirstCorrectOn(Guid questionId) =>
        Teams.FirstOrDefault(gt => ResponseFor(questionId, gt.Id)?.IsFirstCorrect == true);

    /// <summary>
    /// Who the rules say should hold the bonus, based on the order the host worked the stack.
    /// </summary>
    public Guid? SuggestedFirstCorrectOn(Guid questionId) =>
        QuestionsById.TryGetValue(questionId, out var question)
            ? ScoreRules.SuggestFirstCorrect(question, question.Responses)
            : null;

    public int PointsFor(Guid gameTeamId) =>
        Standings.FirstOrDefault(s => s.GameTeamId == gameTeamId)?.Points ?? 0;

    /// <summary>Total points available across the whole night, for context on the board.</summary>
    public int MaxPossiblePoints => Questions.Sum(ScoreRules.MaxPoints);
}
