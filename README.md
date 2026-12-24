# Showdown Meta Tracker

<img width="1470" height="831" alt="image" src="https://github.com/user-attachments/assets/c3375032-96f9-4c99-bf7c-b91b6bac32d3" />
https://kind-mud-06798320f.6.azurestaticapps.net/#/gen9ou/usage
domain name is WIP :)

Track what's actually being played on Pokémon Showdown: the most popular Pokémon, their most common sets, and the full teams and cores that are winning on the ladder right now.

Smogon's monthly usage stats tell you what was popular last month. This project combines those stats with recent high-ladder replays, so you can also see what's trending this week.

The focus is Showdown's singles ladder (OU, UU, Ubers, National Dex and friends). VGC already has good dedicated trackers, so it isn't a priority here.

**Status:** early development. This is a personal project and is not affiliated with Smogon or Pokémon Showdown.

## Features

**Pokémon and sets** (from Smogon usage stats)

- Top Pokémon by usage % for any format and rating cutoff (e.g. `gen9ou`, 1825+)
- Most common moves, items, abilities, EV spreads, natures and Tera types for each Pokémon
- Most common teammates and checks/counters
- Month-on-month changes: rising and falling picks
- The most common set for any Pokémon (or a whole team) as a Showdown import paste

**Teams and cores** (from Showdown replays)

- Rebuilds the six Pokémon on each team from team preview in recent high-rated replays
- Most common full teams and 2–3 Pokémon cores
- Win rate by Pokémon, by core and by team
- Weekly trends, so new tech shows up before the monthly stats do

**API and frontend**

- REST API with endpoints like `/formats/gen9ou/top`
- Web dashboard with usage tables and charts, set cards, team cards, cores and trend sparklines

## How it works

```
 ┌────────────────────┐      ┌─────────────────────┐
 │ Smogon usage stats │      │ Showdown replays    │
 │ (monthly JSON)     │      │ (search + log JSON) │
 └─────────┬──────────┘      └──────────┬──────────┘
           │                            │
           ▼                            ▼
   ┌──────────────────────────────────────────┐
   │ Ingest jobs (scheduled Azure Functions)  │
   │  • StatsIngest:  daily check, downloads  │
   │                  only new months         │
   │  • ReplayIngest: every few hours         │
   └────────────────────┬─────────────────────┘
                        ▼
              ┌───────────────────┐
              │ Database          │
              │ (PostgreSQL)      │
              └─────────┬─────────┘
                        ▼
              ┌───────────────────┐      ┌──────────────┐
              │ ASP.NET Core API  │ ───▶ │ Web frontend │
              └───────────────────┘      └──────────────┘
```

### Data sources

| Source | URL | What it gives you |
|---|---|---|
| Smogon usage stats | https://www.smogon.com/stats/ | Monthly folders such as `2026-11/`. The `chaos/` subfolder holds one JSON file per format and rating cutoff (e.g. `chaos/gen9ou-1825.json`) with usage, moves, items, abilities, spreads, Tera types, teammates and checks/counters for every Pokémon. |
| Replay search | https://replay.pokemonshowdown.com/search.json?format=gen9ou | Up to 51 recent public replays for a format (a 51st result means there's another page). Page back with `&before=<uploadtime of the last result>`. |
| Single replay | `https://replay.pokemonshowdown.com/<replay-id>.json` | Players, ratings and the full battle log. Team preview lines (`\|poke\|p1\|Great Tusk, L100\|`) give all six species on each side, and the `\|win\|` line gives the winner. |

Replays only show what was revealed during the battle, so full sets (exact EVs, unused moves) can't be recovered from them. That's why the set data comes from Smogon stats and the team data comes from replays.

### Being polite

- Every request identifies itself with a `User-Agent` and waits at least `Ingest__RequestDelayMs` (1 s) since the last request to the same host. 429 and 5xx responses back off and retry.
- Stats files and replay logs never change once published, so they're cached on disk (`Ingest__CacheDirectory`) and never downloaded twice.
- The stats job fetches only Smogon's small index page each day and downloads a chaos file only when a month isn't in the database yet.
- The replay job only downloads replays at or above `Ingest__MinReplayRating`, stops after `Ingest__MaxReplayPagesPerRun` search pages, and stops as soon as it reaches a page it already imported.

## Tech stack

| Layer | Choice |
|---|---|
| Language | C# / .NET 10 |
| API | ASP.NET Core minimal APIs |
| Scheduled ingest | Azure Functions, isolated worker (timer triggers) |
| Database | PostgreSQL with Entity Framework Core (Npgsql) |
| Frontend | React + Vite + TypeScript, with Recharts for charts |
| Hosting | Azure App Service + Azure Database for PostgreSQL |
| CI | GitHub Actions (build, test; manual deploy workflow) |
| Tests | xUnit |

## Project structure

```
showdown-meta-tracker/
├── src/
│   ├── Tracker.Api/          # ASP.NET Core REST API
│   ├── Tracker.Ingest/       # Azure Functions (timer triggers) and the ingest services
│   ├── Tracker.Ingest.Cli/   # Command line for one-off runs: stats, replays, migrate
│   ├── Tracker.Core/         # Parsers, analytics, Showdown export, id -> name table
│   └── Tracker.Data/         # EF Core DbContext and migrations
├── web/                      # React frontend
├── tests/
│   ├── Tracker.Core.Tests/   # Parser and analytics unit tests (+ Samples/)
│   └── Tracker.Api.Tests/    # API integration tests and replay ingest tests
├── tools/names/              # Regenerates the id -> display name table from @pkmn/dex
├── docker-compose.yml        # Local PostgreSQL
└── README.md
```

## Getting started

### Prerequisites

- .NET 10 SDK
- Node.js 20+
- Docker (for the local database)
- Azure Functions Core Tools v4 (only to run the timer triggers locally; the CLI below doesn't need it)

### Run locally

```bash
# 1. Clone
git clone https://github.com/waynewayne12/showdown-meta-tracker.git
cd showdown-meta-tracker

# 2. Start PostgreSQL
docker compose up -d

# 3. Apply database migrations
dotnet tool restore
dotnet ef database update --project src/Tracker.Data --startup-project src/Tracker.Api
#    (or: dotnet run --project src/Tracker.Ingest.Cli -- migrate)

# 4. Load some data
dotnet run --project src/Tracker.Ingest.Cli -- stats --month 2026-11 --format gen9ou --cutoff 1825
dotnet run --project src/Tracker.Ingest.Cli -- stats --months 3          # latest 3 months, for trends
dotnet run --project src/Tracker.Ingest.Cli -- replays --format gen9ou --pages 10

# 5. Run the API (http://localhost:5000)
dotnet run --project src/Tracker.Api

# 6. Run the frontend (http://localhost:5173)
cd web && npm install && npm run dev
```

In development the API applies migrations on startup, and Vite proxies `/api/*` to `http://localhost:5000`.

### Ingest CLI

```
dotnet run --project src/Tracker.Ingest.Cli -- <command>

  migrate                                   Apply database migrations
  stats   [--month 2026-11 | --months 3] [--format gen9ou,gen9uu] [--cutoff 1825] [--force]
  replays [--format gen9ou] [--pages 10] [--min-rating 1500]
```

The timer triggers live in `Tracker.Ingest` (Azure Functions). To run them locally, copy `src/Tracker.Ingest/local.settings.example.json` to `local.settings.json` and run `func start` in that folder.

## Configuration

Settings live in `appsettings.json` and can be overridden with environment variables.

| Setting | Default | Description |
|---|---|---|
| `ConnectionStrings__Tracker` | local Docker database | PostgreSQL connection string |
| `Ingest__Formats` | `gen9ou` | Comma-separated formats to track |
| `Ingest__RatingCutoff` | `1825` | Smogon stats cutoff to import (0, 1500, 1695 or 1825 for OU; 0, 1500, 1630 or 1760 for most other tiers) |
| `Ingest__StatsMonths` | `3` | How many recent months the stats job keeps imported |
| `Ingest__MinReplayRating` | `1500` | Ignore replays below this ladder rating |
| `Ingest__MaxReplayPagesPerRun` | `10` | Search pages (50 replays each) per format per run |
| `Ingest__MaxReplayAgeDays` | `14` | Don't page back further than this |
| `Ingest__RequestDelayMs` | `1000` | Minimum gap between requests to the same host |
| `Ingest__CacheDirectory` | `.cache` | On-disk cache for stats files and replay logs |
| `Ingest__StatsSchedule` | `0 0 6 * * *` | When the stats job checks for a new month (CRON, Functions only) |
| `Ingest__ReplaySchedule` | `0 0 */4 * * *` | How often to pull new replays (CRON, Functions only) |
| `Cors__Origins__0` | `http://localhost:5173` | Frontend origin allowed to call the API |
| `Database__MigrateOnStartup` | `true` in Development | Apply migrations when the API starts |

## API

All endpoints are `GET`. `{format}` is a Showdown format id such as `gen9ou`; `{name}` can be a name or slug (`great-tusk`, `Great Tusk`).

| Endpoint | Description |
|---|---|
| `/formats` | Formats with data available: months, cutoffs, replay count |
| `/formats/{format}/top?month=2026-11&cutoff=1825&limit=50` | Top Pokémon by usage, with change vs the previous month |
| `/formats/{format}/pokemon/{name}?month=&cutoff=&days=7` | Common sets, teammates, counters, recent replay win rate and the most common set as a paste |
| `/formats/{format}/trends?months=3` | Biggest risers and fallers across Smogon months |
| `/formats/{format}/trends/weekly?weeks=4` | Biggest risers and fallers by week, from replays |
| `/formats/{format}/teams?days=7&minGames=20` | Most common full teams from recent replays, with win rates |
| `/formats/{format}/cores?size=2&days=7&minGames=10` | Most common pairs (`size=2`) or trios (`size=3`), with win rates |
| `/formats/{format}/replay-usage?days=7` | Share of teams and win rate for every Pokémon in recent replays |
| `/formats/{format}/export?team=Great Tusk,Kingambit,...` | A Showdown import paste of the most common set for each Pokémon (text/plain) |

When `month` or `cutoff` is left out, the latest month at the highest imported cutoff is used. Win rates leave out ties.

Example response for `/formats/gen9ou/pokemon/great-tusk` (trimmed):

```json
{
  "pokemon": "Great Tusk",
  "format": "gen9ou",
  "month": "2026-11",
  "cutoff": 1825,
  "rank": 1,
  "usage": 0.312,
  "abilities": [{ "name": "Protosynthesis", "share": 1.0 }],
  "items": [{ "name": "Booster Energy", "share": 0.41 }],
  "moves": [{ "name": "Headlong Rush", "share": 0.88 }],
  "teraTypes": [{ "name": "Steel", "share": 0.27 }],
  "spreads": [{ "spread": "Jolly:0/252/4/0/0/252", "share": 0.19 }],
  "teammates": [{ "name": "Kingambit", "share": 0.34 }],
  "counters": [{ "name": "Corviknight", "score": 0.62, "matchups": 520 }],
  "replays": { "days": 7, "games": 105, "winRate": 0.52, "teamShare": 0.46 },
  "export": "Great Tusk @ Booster Energy\nAbility: Protosynthesis\n..."
}
```

(Numbers are illustrative.) Move shares are per set, so they add up to about 4. Counter `score` is Smogon's "KOs or forces out" probability minus four standard deviations.

## Roadmap

- [x] Parse Smogon chaos JSON into the database
- [x] `/top` and `/pokemon/{name}` endpoints
- [x] Replay ingest: search, download, parse team preview and winner
- [x] Team and core aggregation with win rates
- [x] Frontend: usage table, set cards, team cards
- [x] Month-on-month and week-on-week trend views
- [x] Export a team to Showdown's import format
- [ ] Deploy to Azure with GitHub Actions (workflow is in place; needs Azure resources and secrets)
- [ ] Support more formats (UU, Ubers, National Dex): set `Ingest__Formats`; check cutoffs per tier
- [ ] Pre-aggregate replay stats in the database once there's too much data to aggregate per request

## Testing

```bash
dotnet test
cd web && npm run build
```

The parsers are tested against saved sample files in `tests/Tracker.Core.Tests/Samples/`, so tests don't hit Smogon or Showdown. The API tests run against an in-memory SQLite database seeded through the same importers the ingest jobs use.

## Display names

Smogon's chaos files use ids (`headlongrush`, `boosterenergy`). `src/Tracker.Core/Resources/names.json` maps them back to display names and is generated from [`@pkmn/dex`](https://github.com/pkmn/ps). After a new game or DLC, regenerate it:

```bash
cd tools/names && npm install && npm run generate
```

## Acknowledgements

- [Smogon University](https://www.smogon.com/) for publishing usage statistics
- [Pokémon Showdown](https://pokemonshowdown.com/) for the public replay archive and sprites
- [@pkmn](https://github.com/pkmn) for the Pokémon data used to build the name table

Pokémon and all related names are trademarks of Nintendo, Game Freak and The Pokémon Company. This project is unofficial and non-commercial.

## License

MIT
