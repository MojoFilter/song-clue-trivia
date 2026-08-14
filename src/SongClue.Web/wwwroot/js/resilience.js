// Circuit resilience.
//
// The venue monitor is unattended on a wall and the host is on stage with his hands full, so
// nobody is going to notice a "Failed to rejoin" dialog and click Retry. Blazor's defaults give
// up after a handful of attempts; here we retry for much longer with a backoff, and reload the
// page outright once the built-in handler has exhausted itself.
//
// Safe on both surfaces: the host console keeps no game state in the circuit, so a reload
// re-reads everything from the database and loses nothing.

const MAX_RETRIES = 60;
const MAX_INTERVAL_MS = 10000;

function reloadOnGiveUp() {
    const modal = document.getElementById('components-reconnect-modal');

    if (!modal) {
        return;
    }

    // Blazor stamps these classes on the modal when it has stopped trying. A paused session is
    // excluded deliberately: that one is the server asking to hold, not a broken connection.
    const terminal = ['components-reconnect-failed', 'components-reconnect-rejected'];

    const observer = new MutationObserver(() => {
        if (terminal.some((cls) => modal.classList.contains(cls))) {
            observer.disconnect();
            // Brief delay so a transient flap doesn't cause a reload loop.
            setTimeout(() => location.reload(), 3000);
        }
    });

    observer.observe(modal, { attributes: true, attributeFilter: ['class'] });
}

Blazor.start({
    circuit: {
        reconnectionOptions: {
            maxRetries: MAX_RETRIES,
            retryIntervalMilliseconds: (attempt) =>
                Math.min(500 * Math.pow(1.4, attempt), MAX_INTERVAL_MS),
        },
    },
}).then(reloadOnGiveUp);
