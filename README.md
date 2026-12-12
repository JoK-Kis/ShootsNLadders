# ShootsNLadders

A small self-hosted daily check-in app. Once a day, each user rates how they feel from 1–10 in three categories (**physical**, **mental** and **emotional**) and can add a short note. The app shows the ratings over time on a graph and will later suggest warning signs like burnout or high mental load.

It's a personal learning project for C# and .NET, built for a handful of users and hosted on a single machine at home.

## Status

Work in progress. The backend is being built first, one piece at a time.

- [x] Core: `Entry` entity, repository and unit-of-work interfaces, `EntryService` business rules
- [x] Infrastructure: EF Core + SQLite (`AppDbContext`, table configuration, `EntryRepository`)
- [x] API project and startup configuration (`Program.cs`)
- [x] DTOs and `EntriesController` (save and list entries)
- [x] First database migration
- [x] Edit and delete past days (`GET`/`PUT`/`DELETE /api/entries/{date}`)
- [x] Graph data: filter entries by date range (`?from=&to=`)
- [x] Login, refresh and logout (JWT access token + rotating refresh cookie); entries are private per user
- [x] Invite codes and registration
- [x] Password reset with recovery codes and admin reset codes
- [x] Rate limiting per endpoint group (unassigned endpoints get the strictest limit)
- [x] Per-user time zones (no logging days that haven't started for you yet)
- [x] Notes and ratings encrypted in the database (AES-256-GCM)
- [x] Tests: xUnit unit tests for the business rules and integration tests against the real app (80 tests)
- [x] Docker image (distroless, non-root) and a `compose.yaml` that runs migrations before the API
- [x] CI on GitHub Actions: formatting, analyzers as errors, vulnerable-package audit, tests with coverage, workflow and Dockerfile linting, image scanning, CodeQL, Dependabot; images are published to `ghcr.io/jok-kis/shootsnladders-api`

Next up is step 8 (insights), once the research on burnout and mental-load signals is done. See the roadmap below.

## Tech stack

| Part | Choice |
|---|---|
| Backend | C# / .NET 11, ASP.NET Core Web API (controllers) |
| Database | SQLite through EF Core 11 |
| Frontend (later) | React + Vite + TypeScript as an installable web app (PWA) |
| CI | GitHub Actions; images on GitHub Container Registry |
| Hosting (later) | Docker Compose on a 2017 MacBook Pro running Ubuntu Server, behind Caddy (HTTPS), DuckDNS and port forwarding |

## Project layout

```
server/
  src/
    ShootsNLadders.Api/             HTTP layer: controllers, DTOs, Program.cs
    ShootsNLadders.Core/            entities, business rules, interfaces (references nothing)
    ShootsNLadders.Infrastructure/  EF Core + SQLite: DbContext, table config, repositories
  tests/
    ShootsNLadders.Core.Tests/      unit tests (business rules, hand-written fakes)
    ShootsNLadders.Api.Tests/       integration tests (real app in memory, temporary SQLite)
  Dockerfile, compose.yaml          container image and how it runs on the server
.github/                            CI, CodeQL and Dependabot
```

Dependencies point inwards: **Api → Core ← Infrastructure**. Core doesn't know about EF Core or HTTP.

## Running it locally

**Requirements:** .NET 11 SDK (`dotnet --version` should show 11.x).

```bash
cd server
dotnet tool restore            # installs the pinned dotnet-ef tool
cp .env.example .env           # working dev config (git-ignored); admin login is admin / dev
dotnet ef database update --project src/ShootsNLadders.Infrastructure --startup-project src/ShootsNLadders.Api
dotnet run --project src/ShootsNLadders.Api
```

Other useful commands (from `server/`):

```bash
dotnet test                    # all unit and integration tests (they never use your .env)
dotnet format                  # fix formatting; CI fails if this would change anything
ASPNETCORE_ENVIRONMENT=Development docker compose up --build   # try the container setup on http://localhost:8080
```

The API listens on `http://localhost:5035`:

- `POST /api/auth/login` with `{ "userName": "...", "password": "..." }` returns `{ accessToken, accessTokenExpiresAt }` and sets an HttpOnly `refresh_token` cookie
- `POST /api/auth/refresh` returns a new access token (and rotates the cookie); `POST /api/auth/logout` ends the session
- `POST /api/auth/register` with `{ "userName", "password", "inviteCode", "timeZone" }` (IANA id like `Europe/Vilnius`) creates an account (invite required) and logs in
- `POST /api/auth/register` also returns 8 one-time `recoveryCodes`; `POST /api/auth/reset-password` with `{ "userName", "recoveryCode", "newPassword" }` resets a forgotten password; `POST /api/auth/recovery-codes` with `{ "password" }` (logged in) issues new codes
- `PUT /api/me/time-zone` with `{ "timeZone": "Europe/Vilnius" }` changes your time zone (decides what "today" is for you)
- Admin only: `POST /api/admin/users/{userName}/reset-code` issues a reset code valid for 24 hours
- Admin only: `POST /api/admin/invites` creates a single-use invite (the code is shown once), `GET /api/admin/invites` lists them, `DELETE /api/admin/invites/{id}` revokes an unused one
- All `/api/entries` endpoints need `Authorization: Bearer <accessToken>` and only see the logged-in user's entries

- `POST /api/entries` logs a day, e.g. `{ "date": "2026-11-28", "physical": 7, "mental": 5, "emotional": 6, "note": "gym day" }`
- `GET /api/entries` lists entries, newest first. Optional `?from=2026-11-01&to=2026-11-30` (inclusive, either can be left out) filters by date; no parameters returns all history
- `GET /api/entries/{date}` returns one day, e.g. `/api/entries/2026-11-28` (404 if none)
- `PUT /api/entries/{date}` replaces a day's ratings and note, e.g. `{ "physical": 8, "mental": 6, "emotional": 7 }` (404 if the day has no entry; never creates)
- `DELETE /api/entries/{date}` permanently deletes a day (204, or 404 if none)
- `GET /openapi/v1.json` is the OpenAPI description (development only)

The app refuses to start if `ConnectionStrings__Default`, a `Jwt__SigningKey` of at least 32 characters or a valid `Encryption__Key` is missing from `.env`. The example file creates the admin user `admin` / `dev` on first start. Its keys are public development values; the app refuses to start outside Development while they're still set.

## Configuration

- `appsettings.json` (committed): settings that are the same everywhere and not secret, like logging levels.
- `server/.env` (git-ignored): per-machine values and secrets, like the connection string, the JWT signing key and the encryption key. **Back up `Encryption__Key`: without it, entries can't be decrypted.** Loaded with the DotNetEnv package in development. In production, Docker Compose passes it to the container with `env_file:`.

## Roadmap

Steps 1–11 make up version 1.0.

1. Skeleton and file layout ✓
2. Save and list daily entries ✓
3. Edit and delete past days ✓
4. Graph data: ratings over a date range ✓
5. Accounts and invite codes ✓
6. Tests ✓
7. CI/CD + Docker ✓
8. Cycle tracking and insights (patterns in your own ratings, burnout and mental-load signals) ← *next, waiting on research*
9. Frontend
10. Daily push reminders
11. Deployment of version 1.0 to the home server
12. Later: offline logging, backups, ML.NET predictions

## Docs for contributors

- [`CLAUDE.md`](CLAUDE.md): project rules and every design decision made so far
- [`redflags.md`](redflags.md): known limitations and planned fixes
