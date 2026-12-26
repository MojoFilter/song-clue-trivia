using SongClue.Core.Entities;

namespace SongClue.Core.Scoring;

/// <summary>A team's line on tonight's board.</summary>
public sealed record TeamGameScore(
    Guid GameTeamId,
    Guid TeamId,
    string TeamName,
    string? Color,
    int Points,
    int QuestionsScored,
    int FirstCorrectCount,
    int RegistrationOrder)
{
    /// <summary>Competition rank: ties share a position and the next rank skips (1, 2, 2, 4).</summary>
    public int Rank { get; init; }
}

/// <summary>One team's points from one game — the unit season standings aggregate over.</summary>
public readonly record struct TeamGamePoints(
    Guid TeamId,
    string TeamName,
    string? Color,
    Guid GameId,
    int Points,
    int FirstCorrectCount);

/// <summary>A team's line on the season leaderboard.</summary>
public sealed record TeamSeasonScore(
    Guid TeamId,
    string TeamName,
    string? Color,
    int Points,
    int GamesPlayed,
    int FirstCorrectCount,
    int BestGamePoints)
{
    public int Rank { get; init; }
}

/// <summary>
/// Aggregation of scored responses into the boards shown on the venue monitor and the public
/// season page. Pure, like <see cref="ScoreRules"/>.
/// </summary>
public static class Standings
{
    /// <summary>
    /// Tonight's standings.
    /// </summary>
    /// <param name="gameTeams">Participating teams with their <c>Responses</c> loaded.</param>
    /// <param name="questions">Every question in the game, keyed by id — needed for point values.</param>
    /// <remarks>
    /// Ordering is a total order on purpose: points, then first-correct count, then
    /// registration order. Determinism matters as much as fairness here, because a board that
    /// reshuffles equal-scoring teams between renders looks broken on a 60-inch screen.
    /// Using first-correct count as the tiebreaker rewards speed, which suits a trivia night —
    /// but it is a house rule, and it is the one line to change if the host wants another.
    /// </remarks>
    public static List<TeamGameScore> ForGame(
        IEnumerable<GameTeam> gameTeams,
        IReadOnlyDictionary<Guid, Question> questions)
    {
        ArgumentNullException.ThrowIfNull(gameTeams);
        ArgumentNullException.ThrowIfNull(questions);

        var rows = gameTeams
            .Select(gt =>
            {
                var scored = gt.Responses
                    .Where(r => questions.ContainsKey(r.QuestionId))
                    .ToList();

                return new TeamGameScore(
                    GameTeamId: gt.Id,
                    TeamId: gt.TeamId,
                    TeamName: gt.Team?.Name ?? "(unnamed team)",
                    Color: gt.Team?.Color,
                    Points: scored.Sum(r => ScoreRules.TotalFor(questions[r.QuestionId], r)),
                    QuestionsScored: scored.Count(r => !r.NotSubmitted),
                    FirstCorrectCount: scored.Count(r =>
                        r.IsFirstCorrect
                        && questions[r.QuestionId].AllowsFirstCorrectBonus
                        && ScoreRules.IsAllCorrect(questions[r.QuestionId], r)),
                    RegistrationOrder: gt.RegistrationOrder);
            })
            .OrderByDescending(r => r.Points)
            .ThenByDescending(r => r.FirstCorrectCount)
            .ThenBy(r => r.RegistrationOrder)
            .ToList();

        return AssignRanks(rows, r => r.Points, (r, rank) => r with { Rank = rank });
    }

    /// <summary>
    /// Projects a fully loaded game into per-team point totals for season aggregation.
    /// Demo games contribute nothing, so practice runs can never pollute the leaderboard.
    /// </summary>
    public static List<TeamGamePoints> ToTeamGamePoints(
        Game game,
        IReadOnlyDictionary<Guid, Question> questions)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(questions);

        if (game.IsDemo)
        {
            return [];
        }

        return ForGame(game.GameTeams, questions)
            .Select(row => new TeamGamePoints(
                row.TeamId,
                row.TeamName,
                row.Color,
                game.Id,
                row.Points,
                row.FirstCorrectCount))
            .ToList();
    }

    /// <summary>
    /// The season leaderboard. Every game a team played counts — a simple sum, which is the
    /// assumption to revisit if the host turns out to drop a team's worst nights.
    /// </summary>
    public static List<TeamSeasonScore> ForSeason(IEnumerable<TeamGamePoints> gamePoints)
    {
        ArgumentNullException.ThrowIfNull(gamePoints);

        var rows = gamePoints
            .GroupBy(p => p.TeamId)
            .Select(g => new TeamSeasonScore(
                TeamId: g.Key,
                // Take the most recent spelling: teams do rename themselves mid-season.
                TeamName: g.Last().TeamName,
                Color: g.Select(p => p.Color).LastOrDefault(c => c is not null),
                Points: g.Sum(p => p.Points),
                GamesPlayed: g.Select(p => p.GameId).Distinct().Count(),
                FirstCorrectCount: g.Sum(p => p.FirstCorrectCount),
                BestGamePoints: g.Max(p => p.Points)))
            .OrderByDescending(r => r.Points)
            .ThenByDescending(r => r.BestGamePoints)
            .ThenByDescending(r => r.FirstCorrectCount)
            .ThenBy(r => r.TeamName, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return AssignRanks(rows, r => r.Points, (r, rank) => r with { Rank = rank });
    }

    /// <summary>
    /// Standard competition ranking over a list already in final order: equal scores share a
    /// rank and the following rank skips ahead.
    /// </summary>
    private static List<T> AssignRanks<T>(
        List<T> ordered,
        Func<T, int> pointsOf,
        Func<T, int, T> withRank)
    {
        var ranked = new List<T>(ordered.Count);
        var rank = 0;
        var index = 0;
        int? previousPoints = null;

        foreach (var row in ordered)
        {
            index++;
            var points = pointsOf(row);

            if (previousPoints is null || points != previousPoints)
            {
                rank = index;
                previousPoints = points;
            }

            ranked.Add(withRank(row, rank));
        }

        return ranked;
    }
}
