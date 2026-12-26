# SongClue Trivia

A hosting app for **SongClue Trivia** — the pub trivia night Gypsy Sparrow runs at Florida
venues. Built around the host's actual bottleneck: registering a lot of teams fast, and scoring
every team's paper answer sheet after every question without falling behind.

Three surfaces:

| Surface | Route | For |
|---|---|---|
| Host console | `/host/{gameId}` | Phone-first. Registration, rapid scoring, running totals, display control. |
| Venue display | `/d/{code}` | Full-bleed monitor. Theme, question, answer reveal, standings. Zero interaction. |
| Public season page | `/s/{slug}` | Read-only season leaderboard. |
| Authoring | `/admin` | Seasons, venues, and writing the questions ahead of the night. |

---

## Running it

Needs the **.NET 10 SDK** and a container runtime (Docker Desktop or Podman) for PostgreSQL.

```bash
dotnet run --project src/SongClue.AppHost
```

Aspire starts PostgreSQL, applies migrations, and launches the web app. The dashboard URL (with
a login token) is printed on startup; the web app's own URL is listed there as the `web` resource.

Then: **Start a practice game** on the home page. It seeds a full night — 18 questions plus a
final, 14 teams already registered — so the scoring flow can be rehearsed without touching a real
season. Practice games are flagged and never reach the leaderboard.

### Without Aspire

The web project runs standalone from a plain connection string, which keeps a local-only
deployment possible if venue connectivity ever proves unreliable:

```bash
ConnectionStrings__songcluedb="Host=localhost;Database=songclue;Username=postgres;Password=postgres" dotnet run --project src/SongClue.Web
```

### Configuration & Docker

Environment variables for cloud or container deployments:

- `ConnectionStrings__songcluedb` — PostgreSQL connection string (required).
- `SongClue__HostPasscode` — single-host passcode protecting `/`, `/host/*`, and `/admin/*`.
  In `Development` mode, leaving this blank keeps host pages open for local testing. In
  `Production`, host pages stay locked until a passcode is set. Public routes (`/d`, `/d/{code}`,
  `/s/{slug}`) remain anonymous.
- `SongClue__TimeZone` — IANA timezone for displaying and scheduling game dates (defaults to
  `America/New_York`).

Build and run as a **single-instance** container with WebSockets enabled:

```bash
docker build -t songclue-trivia .
docker run -p 8080:8080 \
  -e ConnectionStrings__songcluedb="Host=...;Database=songclue;Username=...;Password=..." \
  -e SongClue__HostPasscode="change-me" \
  -e SongClue__TimeZone="America/New_York" \
  songclue-trivia
```

### Deploying to Azure Container Apps + Neon ($0/mo)

1. **Create a free PostgreSQL database on Neon** and copy the connection string (either the
   `postgresql://...` URI or ADO.NET format — both are accepted).
2. **Push to `main` on GitHub.** [deploy-azure.yml](.github/workflows/deploy-azure.yml) builds
   and pushes the container image to GitHub Container Registry (`ghcr.io`).
3. **Provision the Azure Container App** (pinned to `0..1` replicas to stay in the free grant
   and keep the in-process broadcaster single-instance):
   ```powershell
   az login
   .\scripts\deploy-azure.ps1 `
     -ConnectionString "postgresql://..." `
     -HostPasscode "your-host-passcode"
   ```
   If your `ghcr.io` package is private, pass `-GhcrUsername` and `-GhcrToken` (a GitHub PAT with
   `read:packages`), or set the package visibility to Public in GitHub.
4. **Optional auto-deploy & custom domain**:
   - In GitHub repo Settings → Secrets and variables → Actions, set variables
     `AZURE_CONTAINER_APP=songclue-trivia` and `AZURE_RESOURCE_GROUP=songclue-rg`, plus secret
     `AZURE_CREDENTIALS` from `az ad sp create-for-rbac --sdk-auth` so future pushes deploy
     automatically.
   - Add a custom domain with a free managed TLS cert in Azure Portal → Container App → Custom
     domains.

### Tests

```bash
dotnet test
```

160 tests, all against `SongClue.Core` — the scoring rules, standings, team matching, game
scaffolding, cross-venue cloning, connection string normalization, and demo content. The engine is
pure functions over plain objects, so none of it needs a database.

### Migrations

```bash
dotnet ef migrations add <Name> --project src/SongClue.Core --output-dir Data/Migrations
```

A design-time factory means this never boots the web app or Aspire.

---

## Architecture

**.NET 10 · Blazor Web App (global `InteractiveServer`) · EF Core + PostgreSQL · Aspire · custom CSS**

```
src/SongClue.AppHost          Aspire: PostgreSQL + web + dashboard
src/SongClue.ServiceDefaults  OpenTelemetry, health checks, resilience
src/SongClue.Core             Entities, scoring rules, game shapes, DbContext, migrations
src/SongClue.Web              Blazor: host console, display, public, authoring
tests/SongClue.Core.Tests     xUnit
```

Blazor Server's SignalR circuit gives push updates for free — one host mutating state, several
screens reflecting it. No REST layer, no client-side store, no polling.

### The load-bearing rule

> **No game state lives in a Blazor circuit.** Every host action is a database write, then a
> broadcast. Listeners re-read on notification and on reconnect.

This is what makes cloud hosting safe in a bar. A dropped connection is a visual hiccup, never a
lost game. `GameView` is a render cache rebuilt from the database on every change — not state.

Supporting pieces:

- `GameBroadcaster` — in-process fan-out keyed by game id. Notifications carry no payload, so one
  missed during a disconnect costs nothing. Swap for Postgres `LISTEN/NOTIFY` if it ever scales out.
- The display polls every 15s behind the notifications. It is unattended on a wall, so it heals
  itself rather than waiting for someone to hit refresh.
- `resilience.js` retries the circuit far longer than Blazor's default and reloads the page if the
  handler gives up.
- Circuits are retained for 5 minutes, so a phone locking mid-scoring rejoins the same session.

### Scoring model

A night is 19 questions: 5 rounds of 2, then 4 rounds of 2, then the final. **200 points.**

Questions are scored one of two ways, per `Question.ScoringMode`:

- **`Components`** (regular questions) — 1 artist + 1 title + 8 answer = **10**, plus 1 for the
  first fully correct sheet. The answer can be split into individually creditable parts for
  partial credit.
- **`DirectTotal`** (the final) — one number, worth **20**. The host reads the sheet, decides
  what it earned, and taps it.

Four deliberate choices:

1. **The final is not modelled as a breakdown.** The host restructures it week to week —
   different answer counts, different weightings — so any fixed component split would be wrong
   most weeks, and keeping one in sync would be busywork that buys nothing. He knows what a sheet
   is worth; the app's job is to take that number and add it up correctly. The answers live in
   `AnswerText` as free text for reading out.
2. **Points are per-question data, never constants.** This is what lets the two modes coexist and
   absorbs ad-hoc bonus answers for free. The authoring UI shows a live total so an edited value
   can't silently drift.
3. **The first-all-correct bonus is derived, not remembered.** A monotonic `ScoredSequence` per
   question tells the app who was first; the host confirms with one tap and can override, because
   he works from a physical stack and may score out of order.
4. **Teams are season-scoped with a normalised name.** Registration type-ahead re-links a
   returning team instead of forking it and splitting its season points.

### Seasons belong to venues

A season runs at **one venue**, and several run concurrently at different venues. The venue — not
the calendar — is what separates one competition from another: each has its own teams, its own
leaderboard, and its own prize.

Consequences worth knowing:

- `Season.VenueId` holds the venue. **Games do not carry one** — `Game.Venue` is a `[NotMapped]`
  read-through to `Season.Venue`, so there is nothing that can drift out of step. Creating a game
  asks only for a date.
- Because teams are season-scoped, a team at one pub is a distinct row from a same-named team at
  another. Two "Quiz Khalifa" teams keep two separate standings, which is what makes the two
  prizes honest.
- Public slugs lead with the venue — `copp-brewery-fall-2026`, not `fall-2026`. Concurrent seasons
  routinely share a name, and `fall-2026-2` would tell a player nothing about which board they are
  looking at.
- Deleting a venue is `Restrict`: seasons behind it hold real results.

`DirectTotal` needed no changes to `ScoreRules`: a question with artist and title worth zero and
no parts already behaves this way, and `IsAllCorrect` already treats a zero-valued component as
satisfied — so full marks still earns the first-correct bonus. Either mode can be set on any
question from the authoring UI.

### Scoring UI

The team list is **one stable alphabetical order, never regrouped by scoring state**. An earlier
version floated unscored teams to the top; it was actively harmful — marking "artist" gave a team
a response, so its row jumped groups mid-edit and the controls moved out from under the host's
finger. A fixed order also means each team sits in the same place all night.

Each row has one-tap **full marks** and **zero** (most of a night's taps), and `⋯` for partial
credit. Every toggle commits on its own — there is no save step to forget.

---

## Open questions for the host

These change defaults, not architecture. The app works without answering them.

1. **Are the clue songs local files or streaming?** This decides whether in-app audio is worth
   building at all. The seam exists (`Question.AudioClipId`, `ClipStartMs/EndMs`) and the question
   screen works with no audio, but if he's on Spotify or Apple Music the honest answer is to keep
   using his phone: DRM makes clip trimming and fading impossible, so integration has no upside.
2. **Is a season always 8 games, and do all games count** — or a team's best N? Standings
   currently sum every game played.
3. **Are answer sheets pre-printed?** If so, generating per-game printable sheets is a cheap win.

Settled:

- **19 questions per night** — 5 rounds of 2, 4 rounds of 2, plus the final. `GameShape.Standard`.
- **The final's point breakdown** — no longer modelled. Scored as a single number, so however he
  restructures it, nothing in the app needs updating.

## Not built yet

- **Audio playback** — deliberately deferred pending question 1.
- **Bulk question import** — worth shaping around however he preps questions today.
