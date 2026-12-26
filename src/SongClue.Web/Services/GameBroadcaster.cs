using System.Collections.Concurrent;

namespace SongClue.Web.Services;

/// <summary>What kind of change just happened, so a listener can decide how much to reload.</summary>
public enum GameChangeKind
{
    /// <summary>Teams registered, removed, or renamed.</summary>
    Teams,

    /// <summary>A response was written, edited, or undone.</summary>
    Scores,

    /// <summary>The current question or the display scene moved.</summary>
    Presentation,

    /// <summary>Game status changed (started, completed).</summary>
    Status,
}

/// <param name="StateVersion">
/// The game's version after the change. A listener that has already rendered this version can
/// ignore the notification, which makes a duplicate broadcast harmless.
/// </param>
public readonly record struct GameChanged(Guid GameId, GameChangeKind Kind, int StateVersion);

/// <summary>
/// In-process fan-out from the host console to every screen watching a game.
/// </summary>
/// <remarks>
/// Deliberately in-memory and single-process. There is one host and one venue, so a Redis
/// backplane would be pure ceremony. If this ever scales out, the seam is here: replace the
/// dictionary with Postgres LISTEN/NOTIFY and every caller stays unchanged.
///
/// Notifications are a latency optimisation, not the source of truth. Every listener reloads
/// from the database when it hears one, and reloads on reconnect regardless — so a broadcast
/// lost during a dropped circuit costs nothing.
/// </remarks>
public sealed class GameBroadcaster(ILogger<GameBroadcaster> logger)
{
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, Func<GameChanged, Task>>> _subscribers = new();

    /// <summary>Registers a listener for one game. Dispose the result to stop listening.</summary>
    public IDisposable Subscribe(Guid gameId, Func<GameChanged, Task> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        var forGame = _subscribers.GetOrAdd(gameId, _ => new ConcurrentDictionary<Guid, Func<GameChanged, Task>>());
        var token = Guid.CreateVersion7();

        forGame[token] = handler;

        return new Subscription(this, gameId, token);
    }

    /// <summary>
    /// Tells every listener for this game that something changed. Never throws: a screen that
    /// fails to refresh must not be able to break the host's action, which has already been
    /// committed by the time this is called.
    /// </summary>
    public async Task PublishAsync(GameChanged change)
    {
        if (!_subscribers.TryGetValue(change.GameId, out var forGame))
        {
            return;
        }

        var tasks = forGame.Select(async pair =>
        {
            try
            {
                await pair.Value(change);
            }
            catch (Exception ex)
            {
                // A dead circuit that never disposed cleanly. Drop it and carry on.
                logger.LogDebug(ex, "Dropping unresponsive listener for game {GameId}.", change.GameId);
                forGame.TryRemove(pair.Key, out _);
            }
        });

        await Task.WhenAll(tasks);
    }

    private void Unsubscribe(Guid gameId, Guid token)
    {
        if (!_subscribers.TryGetValue(gameId, out var forGame))
        {
            return;
        }

        forGame.TryRemove(token, out _);

        if (forGame.IsEmpty)
        {
            _subscribers.TryRemove(gameId, out _);
        }
    }

    private sealed class Subscription(GameBroadcaster owner, Guid gameId, Guid token) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            owner.Unsubscribe(gameId, token);
        }
    }
}
