# GameNight

GameNight keeps track of who wins when a group of friends plays games together, such as FIFA, poker or Catan.
Log a match, and the leaderboard moves on everyone's screen.

![Leaderboard with a score track, king of the month and the latest matches](docs/screenshots/leaderboard.png)

**Built with** ASP.NET Core 10, SignalR, PostgreSQL, EF Core, React (JavaScript, Vite), nginx and Docker Compose.

## Features

- Create a group and invite friends with a code
- Add games as 1v1 or as multiplayer with placements
- Log matches with scores, draws and shared placements
- Elo rating per player and game, and a combined leaderboard for all games
- Head-to-head results, win streaks, king of the month and rating history
- Knockout tournaments seeded by Elo
- Live updates for everyone in the group, without reloading

| Tournament bracket | Rating history |
| --- | --- |
| ![Knockout bracket](docs/screenshots/tournament.png) | ![Elo per game over time](docs/screenshots/ratings.png) |
| **Head to head** | **Logging a multiplayer match** |
| ![Results between two players](docs/screenshots/head-to-head.png) | ![Dialog with players in finishing order](docs/screenshots/log-multiplayer.png) |

## Getting started

You need [Docker](https://docs.docker.com/get-docker/) with Compose. Nothing else has to be installed.

1. Copy the example configuration:

   ```bash
   cp .env.example .env
   ```

2. Open `.env` and fill in the three empty values:

   | Value | What to enter |
   | --- | --- |
   | `POSTGRES_PASSWORD` | Letters and digits, for example from `openssl rand -hex 24` |
   | `JWT_KEY` | At least 32 characters, for example from `openssl rand -hex 32` |
   | `DEMO_PASSWORD` | Any password you want to use for the demo accounts |

3. Start everything:

   ```bash
   docker compose up --build
   ```

4. Open <http://localhost:8088> and log in as `alex@example.com` with your `DEMO_PASSWORD`.

To see the live updates, log in as `maja@example.com` in a private window, open the same group and log a match.

The API documentation is at <http://localhost:8088/api/swagger>.

## Architecture

```mermaid
flowchart LR
    browser["Browser<br/>React"]
    subgraph compose["Docker Compose"]
        nginx["nginx<br/>reverse proxy"]
        frontend["frontend<br/>static files"]
        api["api<br/>ASP.NET Core + SignalR"]
        db[("db<br/>PostgreSQL")]
    end
    browser -- "HTTP + WebSocket" --> nginx
    nginx -- "/" --> frontend
    nginx -- "/api and /hubs" --> api
    api --> db
```

| Folder | Contents |
| --- | --- |
| [`backend/`](backend) | API, SignalR hub, Elo, tournaments, migrations and tests |
| [`database/`](database) | Hand-written SQL views and queries |
| [`frontend/`](frontend) | React app |
| [`nginx/`](nginx) | Reverse proxy configuration |

### From logged match to live update

```mermaid
sequenceDiagram
    participant M as Maja's browser
    participant A as API
    participant D as PostgreSQL
    participant X as Alex's browser
    M->>A: POST /api/groups/{id}/matches
    A->>D: Begin transaction and lock the game
    A->>D: Save match and new Elo ratings
    A->>D: Commit
    A-->>X: SignalR: MatchLogged
    A-->>M: SignalR: MatchLogged
    X->>A: GET leaderboard
    A->>D: Run the SQL in /database
    A-->>X: New leaderboard
```

## How it works

### SignalR

Each browser keeps a WebSocket open to the API and joins a SignalR group for the game group on screen. The server
checks membership before it lets anyone in.

Events only say what changed, for example `MatchLogged`. The browser then loads the data again through the REST API.
That costs one extra request, but all reads go through the same code and access checks, and a late event can never
overwrite newer numbers. After a lost connection, the client joins the group again and refreshes everything it missed.

### Elo rating

Everyone starts at 1000 in each game. The expected score depends on the difference in rating:

```
expected   = 1 / (1 + 10 ^ ((opponent - player) / 400))
new rating = old rating + 32 * (actual - expected)
```

`actual` is 1 for a win, 0.5 for a draw and 0 for a loss. Between two equal players the winner gets 16 points. Beating
someone 400 points ahead gives 29, and beating someone 400 points behind gives 3.

**Multiplayer:** a match is treated as everyone playing everyone, and the better placement wins each pair. The factor
32 is divided by the number of opponents, so a poker night does not count more than a 1v1 match.

**All games:** the combined rating is the average of a player's ratings, weighted by matches played in each game.

### SQL

Statistics are written by hand in [`database/`](database) and use window functions:

| File | Technique |
| --- | --- |
| [`004_win_streaks.sql`](database/views/004_win_streaks.sql) | `LAG`, running `SUM` and `ROW_NUMBER` to find runs of wins |
| [`002_game_leaderboard.sql`](database/views/002_game_leaderboard.sql) | `RANK`, so equal ratings share a place |
| [`king_of_the_month.sql`](database/queries/king_of_the_month.sql) | `RANK` within a month in local time |
| [`rating_history.sql`](database/queries/rating_history.sql) | `LAG` for the change since the previous match |

The views are created by an EF Core migration. The queries need input, so the API runs them with parameters on request.

### Docker

- Multi-stage builds: the final images contain no SDK, Node or source code.
- Health checks decide the start order: database, then API, then nginx.
- Only nginx has a published port. The database is on a network that only the API can reach.
- The database uses a named volume, so data survives `docker compose down`.
- The API runs as a user without root access.

## Configuration

All settings are in `.env`.

| Variable | Default | Description |
| --- | --- | --- |
| `HTTP_PORT` | `8088` | Port on your computer |
| `POSTGRES_DB`, `POSTGRES_USER` | `gamenight` | Database name and user |
| `POSTGRES_PASSWORD` | required | Database password |
| `JWT_KEY` | required | Signs the login tokens |
| `JWT_EXPIRY_MINUTES` | `480` | How long a login lasts |
| `TIME_ZONE` | `Europe/Stockholm` | Decides when a new month starts |
| `DEMO_SEED` | `false` | Adds the demo group. The example file turns it on |
| `DEMO_PASSWORD` | empty | Password for the demo accounts. Required when `DEMO_SEED` is `true` |

Turn `DEMO_SEED` off if others can reach the app. All demo accounts share one password.

## Development

You need the .NET 10 SDK, Node 24 and a PostgreSQL database.

```bash
# API on http://localhost:5080
cd backend/src/GameNight.Api
export ConnectionStrings__Default="Host=localhost;Database=gamenight;Username=...;Password=..."
export Jwt__Key="any-text-with-at-least-32-characters"
dotnet run

# Frontend with hot reload. It sends /api and /hubs to the API.
cd frontend
npm ci
npm run dev
```

### Tests

```bash
cd backend && dotnet test                  # Docker must be running
cd frontend && npm run lint && npm test
```

Elo and the tournament bracket have plain unit tests. Streaks, leaderboards and row locks live in PostgreSQL, so the
integration tests run against a real database in a temporary container. One of them logs twelve matches at the same
time and checks that none is lost.

GitHub Actions runs all tests, builds the images and starts the whole stack on every push.

## Troubleshooting

| Problem | Solution |
| --- | --- |
| `Set JWT_KEY in .env` or `Set POSTGRES_PASSWORD in .env` | Create `.env` from `.env.example` and fill in the empty values |
| `port is already allocated` | Change `HTTP_PORT` in `.env` |
| `password authentication failed` in the API log | The password is set when the volume is created. Change it back, or run `docker compose down -v`, which **deletes all data** |
| No demo group | `DEMO_SEED` must be `true` when the API starts |
| The header says "Reconnecting" | The WebSocket is blocked or the API is down. Check `docker compose ps` and `docker compose logs api` |
| An error about `__EFMigrationsHistory` in the first log lines | Expected with an empty database. EF Core looks for the table before creating it |

## Known limitations

- A logged match cannot be edited or deleted. Every later rating in that game depends on it, so all of them would have
  to be recalculated.
- Login tokens cannot be revoked before they expire, and there are no refresh tokens or password reset.
- Members cannot leave or be removed from a group.
- Live updates work with one API instance. Several would need a Redis backplane for SignalR.
- The app serves plain HTTP. Put it behind a proxy with HTTPS before using it on the internet.
- The API documentation is open to anyone who can reach the app. The endpoints still require login.
