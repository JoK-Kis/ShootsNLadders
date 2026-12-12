# CLAUDE.md

## Rules for working on this project

- **Start every response with "jacob".**
- **Never write code before discussing it with jacob**: explain what you plan to write and the possible alternatives, then wait for approval.
- **Every decision gets real options:** give at least 2–3 genuine alternatives, each with pros and cons. Say which one is the industry norm, and prefer built-in .NET/EF Core tools where they exist (mention them even if not recommended). Never present a question with only one option.
- **Git is jacob's job.** Do not commit, branch, push or otherwise change git history unless jacob says so. Commit and push only when jacob explicitly asks, never automatically after a step. Never add a "Co-Authored-By: Claude" line or any other AI attribution to commits or PRs.
- **Backend first.** Do not build any frontend or UI until jacob says the design is decided.
- **Small steps.** Build bottom-up, one feature at a time. Write one file at a time (or a few only if they're the same kind, e.g. two DTOs) and wait for jacob's approval before the next. Keep plans high-level and decide details only when building each step.
- This is a personal learning project (C# / .NET practice). Explain the patterns you use.
- **Comments only where necessary.** No doc comments or comments that restate the code. Only a short one-line comment for a non-obvious *why* (a gotcha, a workaround, a link to `redflags.md`). Suggest each comment to jacob with the reason it's needed instead of adding it silently. Explanations go in the chat, not the code.

## What the app is

A daily check-in: each user rates how they feel from 1–10 in three categories (physical, mental, emotional), with an optional note. The app shows a graph over time and, later, suggestions about burnout and mental load.

## Stack (decided)

- Backend: C#, .NET 11 (SDK 11.0.100), ASP.NET Core Web API with **controllers** (not minimal APIs)
- Database: SQLite through EF Core
- Frontend (later, design not decided yet): React + Vite + TypeScript as an installable web app (PWA). Phones are a mix of iPhone and Android.
- Insights: rule-based first, possibly ML.NET later

## Hosting (decided, not set up yet)

A 2017 MacBook Pro (i5), wiped and running Ubuntu Server as a dedicated server. Public access through router port forwarding, DuckDNS and Let's Encrypt HTTPS (likely through Caddy). Before deploying, check that the ISP gives a real public IP (not CGNAT).

**Deployment uses Docker + Docker Compose** (decided 2026-11-28): the API and Caddy run as containers on the server, started with `docker compose up`. Details to decide in step 7 (Docker is set up together with CI/CD; deployment itself is step 11):
- Image build (decided): a hand-written multi-stage `Dockerfile` (SDK stage builds, runtime stage runs), not `dotnet publish /t:PublishContainer`.
- The server is Intel (x64) while the dev Mac is Apple Silicon (ARM): images must be built for `linux/amd64` (GitHub's x64 runners do this natively; local builds need `--platform linux/amd64`).
- Compose (decided, `server/compose.yaml`): one file for server and Mac, with both `image:` and `build:`. The database lives in a host folder (bind mount `${DATA_DIR}:/data`, default `./data`; on the server an absolute path that must be `chown 1654:1654` once); backups copy that file. The image tag is pinned in `.env` (`IMAGE_TAG`, required; rollback = change it and `up -d`). A `migrate` service runs the bundle with only the connection string, and `api` waits for it (`depends_on: service_completed_successfully`), so every `up` migrates first; the step 11 deploy script must back up the database before `up`. `api` gets the whole `.env` through `env_file:` and runs as Production unless `ASPNETCORE_ENVIRONMENT` is set.
- Migrations (decided): the bundle ships inside the API image (`/app/efbundle`) and runs as a one-off container (`efbundle --connection ...`) after backing up the database and before the API starts. EF builds the context through `Infrastructure/Data/DesignTimeDbContextFactory.cs` (connection string from `ConnectionStrings__Default`, else `Data Source=shootsnladders.db`; throwaway encryption key), so migrations never run `Program.cs` and need no secrets besides the connection string.
- Runtime image (decided): `aspnet:11.0-resolute-chiseled-extra` (distroless, non-root UID 1654, includes the tzdata that IANA time zones need; plain `-chiseled` would break them). No shell inside. The image ships an empty `/data` owned by the app user so a new named volume mounted there is writable.
- CI (decided, `.github/workflows/ci.yml`): every push and pull request runs `dotnet build` + `dotnet test` (Release) and builds the image; only pushes to `main` and `v*` tags push it to GitHub Container Registry (`ghcr.io/jok-kis/shootsnladders-api`, logged in with the built-in `GITHUB_TOKEN`). Tags from `docker/metadata-action`: `sha-<commit>` on every push, `latest` on `main`, `1.0.0` + `1.0` on a `v1.0.0` git tag. Third-party actions are pinned to full commit SHAs (version in a trailing comment). Checks: a `lint` job (actionlint for workflows, hadolint for the Dockerfile, failing on warnings); the `test` job runs `dotnet format --verify-no-changes`, a Release build where warnings are errors, and tests with coverage (Microsoft.Testing.Extensions.CodeCoverage, Cobertura files uploaded as the `coverage` artifact, no minimum yet); the `image` job builds, scans with Trivy (fails on fixable CRITICAL/HIGH) and only then pushes. Upstream findings we can't fix ourselves (e.g. in Microsoft's base image) go in `server/.trivyignore.yaml` with a `statement` and an `expired_at` date about two weeks out, never permanently. `main` is protected by a GitHub ruleset configured in the repo settings (PRs + the five checks `lint`, `test`, `image`, `analyze (csharp)`, `analyze (actions)` required, no force pushes or deletion, linear history, the admin role can bypass). `codeql.yml` runs GitHub CodeQL (C# + workflows, `security-and-quality`) on pushes, PRs and weekly. `.github/dependabot.yml` opens weekly grouped update PRs for NuGet, the base images and the pinned actions. Secret scanning + push protection are repo settings (turned on by hand).
- Code rules (decided): `server/Directory.Build.props` turns on `TreatWarningsAsErrors`, `AnalysisLevel=latest-recommended`, `EnforceCodeStyleInBuild` and the NuGet vulnerability audit for all packages (direct and transitive). `server/.editorconfig` holds formatting and naming (file-scoped namespaces, `_camelCase` private fields, PascalCase constants and static readonly fields, System usings first) and the few switched-off rules, each with its reason: CA1716/CA1000 (library-only), CA1848/CA1873 (LoggerMessage boilerplate), CA1707 in tests (Method_Scenario_Result names); migrations count as generated code. Format strings and string comparisons use `CultureInfo.InvariantCulture` / `StringComparison.Ordinal`.
- Config: Compose's `env_file:` reads the same `.env` format, replacing systemd `EnvironmentFile=`.

## Feature roadmap

Steps 1–11 are version 1.0.

1. Skeleton: rough file layout only
2. Entries: save and list daily entries
3. Edit and delete past days
4. Graph data: ratings over a date range
5. Accounts and invite codes
6. Tests (xUnit) for what exists so far
7. CI/CD + Docker: containerize the app, build and test automatically on every push (details decided in that step)
8. Cycle tracking and insights: "cycle tracking" means patterns in the user's own ratings (weekly rhythms, streaks, recurring lows), not menstrual cycles; no new data is logged. jacob researches externally which signals and rules map to burnout and mental load; the rules are built from that research (rule-based, explainable, never presented as a diagnosis)
9. Frontend (once the design is decided)
10. Daily push reminders
11. Deployment of version 1.0 to the MacBook server
12. Later: offline logging, backups, ML.NET predictions

**CI** runs on GitHub Actions with GitHub-hosted runners (the repo is public, and GitHub warns against self-hosted runners on public repos: fork pull requests could run code on the server). CI builds, tests and produces the image; the MacBook only pulls and runs finished images. **Background jobs** (e.g. reminders) run on the same MacBook server as the app, not on separate machines.

## Project layout (layered / clean architecture)

```
server/
  src/
    ShootsNLadders.Api/             HTTP layer: controllers, DTOs, Program.cs, DI setup
      Controllers/
      Dtos/                       request/response shapes (never expose entities directly)
      Extensions/                 small helpers, e.g. Error → ProblemDetails
    ShootsNLadders.Core/            domain: entities, interfaces, business rules; no dependencies on other projects
      Common/                     shared building blocks (Result, Error)
      Errors/                     the specific errors per feature (e.g. EntryErrors)
      Entities/
      Interfaces/                 e.g. repository interfaces, implemented in Infrastructure
      Services/                   business logic (entries, later insights)
        Inputs/                   input records services receive (e.g. CreateEntryInput)
        Outputs/                  output records services return when an entity doesn't fit (e.g. AuthTokens)
    ShootsNLadders.Infrastructure/  EF Core + SQLite: DbContext, migrations, repository implementations
      Data/
      Repositories/
  tests/
    ShootsNLadders.Core.Tests/      unit tests for business rules
    ShootsNLadders.Api.Tests/       integration tests against the API
```

Dependency direction: Api → Core ← Infrastructure (Api also references Infrastructure only to register its classes in `Program.cs`). Core references nothing.

Core, Infrastructure, Api, Core.Tests and Api.Tests projects exist, all listed in `server/ShootsNLadders.slnx`. "ShootsNLadders" is the project name (from the folder name "Shoots and laders").

## Design decisions

- **Backend is the source of truth.** Never trust the client: validate every input on the server (DTO validation attributes) and back it up with database constraints, or with a Core check where the column is encrypted.
- **Entries:** one entry per user per day (unique index on `(UserId, Date)`). Ratings are whole numbers 1–10. `Date` is a `DateOnly`, sent by the client and validated by the server (no future dates). `Entry.UserId` is a plain `Guid` in Core; the foreign key to `AspNetUsers` (cascade delete) is configured in Infrastructure.
- **Whose data:** `EntriesController` is `[Authorize]`. Controllers read the user id from the token (`User.GetUserId()`, `Api/Extensions/ClaimsPrincipalExtensions.cs`) and pass it explicitly as the first parameter of every service and repository method; every entries query filters on it. No `ICurrentUser` service and no EF global query filter (explicit works for background jobs too). Another user's entry is simply not found (404, never 403).
- **JWT validation:** `AddJwtBearer` configured from the validated `JwtOptions` (`AddOptions<JwtBearerOptions>().Configure<IOptions<JwtOptions>>`), `MapInboundClaims = false`, `ClockSkew = 0`, only HS256 accepted, `NameClaimType = "name"`, `RoleClaimType = "role"`.
- **Total** (physical + mental + emotional) is a read-only property on the `Entry` entity (`Total => Physical + Mental + Emotional`), computed at runtime and never stored in the database (EF Core ignores it). See `redflags.md` for the possible future fix (SQLite generated column).
- **Data access:** specific repositories (no generic `IRepository<T>`) + Unit of Work. Interfaces in Core, EF Core implementations in Infrastructure. Repository methods only stage changes; services call `IUnitOfWork.SaveChangesAsync()` once per operation (AppDbContext implements `IUnitOfWork`). Async methods take an optional `CancellationToken`; lists are returned as `IReadOnlyList<T>`; lookups return null when not found.
- **Service results:** services return a `Result<T>` (success value or an `Error` with a type: Validation, NotFound, Conflict) instead of throwing for expected failures. Controllers map error types to HTTP status codes. `Result`/`Error` live in `Core/Common/`.
- **Duplicate-save race:** Infrastructure's `SaveChangesAsync` must translate SQLite unique-constraint failures (`DbUpdateException` → `SqliteException` with extended error code 2067, `SQLITE_CONSTRAINT_UNIQUE`) into Core's `UniqueConstraintException`; services catch it and return the matching Conflict error.
- **Notes** are trimmed by the service; empty/whitespace notes are stored as null.
- **DTOs:** sealed records with `init` properties; `required` on every non-optional field (missing JSON fields → 400); data annotations for ranges/lengths using the `Entry` constants. Hand-written mapping (`request.ToInput()`, `EntryResponse.From(entry)`). Responses are minimal: no internal `Id` or `CreatedAt`; the date identifies an entry.
- **HTTP errors:** every error response is ProblemDetails (RFC 9457) with an extra `code` field. Controllers turn a failed `Result` into a response with `this.Problem(result.Error!)` (`Api/Extensions/ProblemExtensions.cs`): Validation → 400, Unauthorized → 401, NotFound → 404, Conflict → 409. Framework errors with an empty body (401 from JwtBearer, unknown URLs, 405) get a ProblemDetails body from `AddProblemDetails()` + `UseStatusCodePages()` (no `code` field).
- **Controllers:** return `ActionResult<T>` with `[ProducesResponseType]` for each status. Creating returns 201 with a `Location` header built by `CreatedAtAction(nameof(GetByDate), ...)`; pass the date as a `yyyy-MM-dd` string (a `DateOnly` route value is formatted as `11/28/2026`). Route dates bind straight to `DateOnly` parameters (`[HttpGet("{date}")]`, invalid → 400); no route constraints. `PUT` returns 200 with the updated entry.
- **Editing and deleting (step 3):** `GET/PUT/DELETE /api/entries/{date}`. `PUT` replaces an existing entry (all fields; 404 if the day has none) and never creates one; `POST` stays the only way to create. The date in the URL identifies the entry and can't be changed (delete + create instead). Delete is a hard delete and returns 204 (404 if nothing to delete). Operations without a return value use the non-generic `Result`. No `UpdatedAt` column for now.
- **Graph data (step 4):** `GET /api/entries?from=&to=` filters the existing list (both optional, inclusive; omitted = unbounded, none = all history). No maximum span (the frontend will have presets like this week/month, a from–to picker and all history). `from` > `to` → 400 `entry.invalid_range`. Only days with entries are returned; missing days are never invented (the graph shows them as gaps, final look decided with the design). The repository/service method is `GetRangeAsync(DateOnly? from, DateOnly? to)`, replacing `GetAllAsync`.
- **Accounts (step 5):** ASP.NET Core Identity used as a library (user store, password hashing, lockout) with our own `AccountController` (register with invite code, login, logout). Not `MapIdentityApi` (its register can't require an invite). Identity types stay in Infrastructure; Core only knows a user id. `AppDbContext` inherits Identity's `IdentityDbContext` (one context, one database, `Entry.UserId` is a real foreign key, one `SaveChangesAsync`). User ids are `Guid`. JWTs are signed with HMAC-SHA256: the key (`Jwt__SigningKey`, at least 32 random bytes) lives in `.env` and the app refuses to start without it; issuer, audience and lifetimes live in `appsettings.json`. Packages: `Microsoft.AspNetCore.Identity.EntityFrameworkCore` (Infrastructure), `Microsoft.AspNetCore.Authentication.JwtBearer` (Api). Tokens:
  - **Access token:** JWT, 10 minutes, validated with `Microsoft.AspNetCore.Authentication.JwtBearer`. The PWA keeps it in memory only (never `localStorage`) and calls refresh on app start.
  - **Refresh token:** random string, 30 days sliding, sent as an HttpOnly + Secure + `SameSite=Strict` cookie scoped to the refresh endpoint. One `UserSession` row per login (device): the token is `{sessionId}.{secret}` (base64url, 32 random bytes of secret) and the row stores only the SHA-256 hash of the current secret. Each refresh replaces the hash and extends `ExpiresAt` (rotation). A secret that doesn't match the stored hash is a replayed old token, so the session is revoked. Sessions are revoked on logout and all of a user's on password change. No version counter (the hash is the version). Concurrent refreshes: the frontend runs only one refresh at a time; no backend grace period.
  - **Login:** username + password only; no email is collected (privacy). No self-service password reset; the admin resets passwords.
  - **Brute force:** per-IP rate limiting only (`auth` group). Identity's per-account lockout is off (`lockoutOnFailure: false`): nobody can lock someone else out and no message reveals that an account exists. Password rules (NIST SP 800-63B style): 12–128 characters, no composition rules (no forced digits/symbols/uppercase), rejected if it equals the username or is on the embedded common-password list (`Infrastructure/Identity/common-passwords.txt`: ~30k common passwords of 12+ characters from SecLists, MIT). Implemented as Identity options plus `PasswordPolicyValidator`; failures map to `auth.weak_password`.
  - **Password reset (no email):**
    - **Recovery codes:** 8 one-time codes returned once by `POST /api/auth/register` (`recoveryCodes`). Stored in our own `RecoveryCodes` table as SHA-256 hashes (not Identity's built-in codes, which are stored in plain text); same `XXXX-XXXX-XXXX` format as invites (`OneTimeCodes` helper). `POST /api/auth/reset-password` takes username + code + new password; wrong username or code gives the same `auth.invalid_recovery_code`. A reset deletes the used code, revokes all sessions, sets the password and logs in, all in one save. `POST /api/auth/recovery-codes` (logged in, requires the current password) replaces the user's codes.
    - **Admin reset:** `POST /api/admin/users/{userName}/reset-code` adds one extra recovery code for that user that expires after 24 hours (`RecoveryCode.ExpiresAt`); the admin sends it and the user resets through the same `reset-password` endpoint. The admin never knows the password. Not Identity's reset tokens (too long to send, need persisted Data Protection keys).
  - **First admin:** seeded on startup from `.env` (`Admin__UserName`, `Admin__Password`) if that user doesn't exist yet, with the `Admin` role. Remove the password from `.env` after changing it.
  - **Auth code layout:** Core defines `IAuthService` (returns `Result`); Infrastructure implements it (`Infrastructure/Identity/AuthService.cs`) with Identity's `UserManager` and the JWT code. Identity is registered with `AddIdentityCore<AppUser>().AddRoles<IdentityRole<Guid>>().AddEntityFrameworkStores<AppDbContext>()` (no `SignInManager`, no cookie schemes). `AuthService` uses `AppDbContext` directly for `UserSession` rows (it already lives in Infrastructure, so no repository). `AppUser` and `UserSession` live in Infrastructure.
  - **XSS hardening:** strict Content-Security-Policy header from Caddy (step 11), no `dangerouslySetInnerHTML`, few npm dependencies. Never log `Authorization` headers or tokens.
- **App passcode:** optional, device-only lock (PIN or Face ID/fingerprint via WebAuthn), built in the frontend phase. The server doesn't know about it (at most a user setting).
- **Encryption:** `Physical`, `Mental`, `Emotional` and `Note` are encrypted with AES-256-GCM (`Infrastructure/Security/FieldEncryptor.cs`) through EF Core value converters in `EntryConfiguration`, so Core and the API only ever see plain values. Stored format: version byte (1) + 12-byte random nonce + 16-byte tag + ciphertext (equal ratings never look equal). The key is `Encryption__Key` in `.env` (32 random bytes, base64; the app refuses to start without a valid one). **Losing the key makes every entry unreadable forever: keep a copy in a password manager.** No database check constraint on ratings (it can't read ciphertext); `EntryService` checks the 1–10 range (`entry.invalid_rating`) as the second line after the DTO. Dates stay plain text for range queries. Plus full-disk encryption (LUKS) on the server in step 11. Users are told: entries are encrypted in the database and the admin doesn't browse them (not zero-knowledge).
- **Rate limiting (step 5):** built-in ASP.NET Core rate limiter, sliding windows, limits in `appsettings.json`. Endpoints are grouped; all endpoints in a group share one bucket per caller. Code lives in `Api/RateLimiting/` (`RateLimitGroups` constants, `RateLimitOptions` bound from `RateLimits` with validation, `RateLimitPolicies` helpers); `UseRateLimiter()` runs after `UseAuthentication()` so per-user limits can read the `sub` claim. Groups: `auth` 5/min per IP (login, register, and the default), `session` 10/min per IP (refresh, logout), `write` 30/min per user (entries POST/PUT/DELETE, regenerating recovery codes), `read` 120/min per user, `admin` 10/min per user (admin controllers, set at class level). Every endpoint gets `[EnableRateLimiting(RateLimitGroups.X)]`; a `GlobalLimiter` applies the `auth` limit to any endpoint without one and to unmatched URLs. The app refuses to start if any endpoint has no group. Never use `[DisableRateLimiting]`. 429 responses are ProblemDetails with code `rate_limited` and `Retry-After`. Behind Caddy (step 11) the `ForwardedHeaders` middleware must supply the real client IP.
- **Services have interfaces** (e.g. `IEntryService`) in `Core/Interfaces/`; controllers depend on the interface.
- **Time:** never call `DateTime.UtcNow` directly; inject .NET's `TimeProvider` so tests can use `FakeTimeProvider`.
- **Future dates:** rejected if after the user's own local today (no margin). Each user has an IANA time zone (`AppUser.TimeZoneId`, e.g. `Europe/Vilnius`, default `UTC`): required at registration (`timeZone`, validated with `TimeZoneInfo.TryFindSystemTimeZoneById`, invalid → 400 `user.invalid_time_zone`), changeable with `PUT /api/me/time-zone`, seeded admin from `Admin__TimeZone`. Core reads it through `IUserProfileService` (implemented in Infrastructure), which background jobs like reminders can use too.
- **Member order in classes:** data first (fields, then properties), then constructors, then methods. No section-header comments.
- **EF Core table rules:** one `IEntityTypeConfiguration<T>` class per entity in `Infrastructure/Data/Configurations/`, picked up with `ApplyConfigurationsFromAssembly`. No EF attributes in Core.
- **Schema changes:** EF Core migrations. Development: `dotnet ef migrations add <Name>` then `dotnet ef database update`. Production: a migration bundle (`dotnet ef migrations bundle --runtime linux-x64 --self-contained`) run during deploy, after backing up the database file.
- **Configuration:** `appsettings.json` (committed) holds settings that are the same everywhere and not secret. `server/.env` (git-ignored) holds per-machine values and secrets, e.g. `ConnectionStrings__Default`; its keys are listed in the committed `server/.env.example`, which is pre-filled with working development values (`cp .env.example .env` is the whole setup; admin `admin`/`dev`). Values marked DEV ONLY are public: `Api/DevelopmentSecrets.cs` refuses to start outside Development while the JWT key, encryption key or admin password still equals the example value. In Development only, the admin seeder skips password rules so `dev` works. No `appsettings.Development.json`. Development loads `.env` with the DotNetEnv package (`Env.TraversePath().NoClobber().Load()`); production passes it to the container with Docker Compose `env_file:`. The app must refuse to start if `ConnectionStrings:Default` is missing.
- **Dependency injection:** all registrations are written directly in the Api's `Program.cs` (no `AddInfrastructure()` extension, no assembly scanning). Plain `AddDbContext<AppDbContext>` (no pooling). The connection string is read and checked in `Program.cs`, then passed to EF Core as a plain string.
- **`IUnitOfWork` registration:** `AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>())` so it is the same instance the repositories use. Never `AddScoped<IUnitOfWork, AppDbContext>()` (creates a second context; saves silently do nothing).
- **Lifetimes:** scoped for anything that touches the database (`AppDbContext`, `IUnitOfWork`, repositories, services). Singleton only for things with no per-request/per-user state whose dependencies are all singletons (e.g. `TimeProvider.System`, later config, HTTP clients, background jobs). Never let a singleton depend on a scoped service (captive dependency).
- **Tests:** xUnit, as step 6 (the backend is in place). Unit tests use hand-written fakes (no mocking library) plus .NET's `FakeTimeProvider`; assertions are plain xUnit `Assert.*` (no Shouldly/FluentAssertions). xUnit v3 on Microsoft.Testing.Platform (opted in by `server/global.json`; test projects need `<OutputType>Exe</OutputType>`, no VSTest packages). Integration tests (`Api.Tests`) start the real app with `WebApplicationFactory` (`ApiFactory`): a temporary SQLite file per factory, migrated before start, and all config set in code with `UseSetting` (never the developer's `.env`; rate limits raised to 1000). A `UserFixture` class fixture registers one user per test class through the real invite + register flow; tests in a class use distinct dates. Cookies need an HTTPS client (`CreateHttpsClient()`). Real limits or a fake clock use `WithSetting`/`WithTime` (built on `WithWebHostBuilder`). JWT expiry can't be faked (the library's `TimeProvider` is internal), so tests check `exp − iat` instead.
- **Trying the API:** no Swagger UI. Use Bruno (installed) and the VS Code REST Client extension (`.http` files, installed). Run the login request first: Bruno reads `userName` and the secret `password` from its Local environment; `entries.http` reads `API_USERNAME`/`API_PASSWORD` from the git-ignored `requests/.env` (keys in `requests/.env.example`).

## Current state (handoff, 2026-12-12)

- **Done:** steps 1–7. Last pushed commit `1d83290`; `main` is protected by the ruleset, so direct pushes only work through jacob's admin bypass. Default from now on: branch + pull request, merge after the checks are green (jacob may still say "push" for small housekeeping, which uses the bypass).
- **CI:** all five checks (`lint`, `test`, `image`, `analyze (csharp)`, `analyze (actions)`) are green on `1d83290`, and `image` pushed it to GHCR as `latest` / `sha-1d83290`. GitHub's anonymous API allows only 60 requests/hour: when polling CI, wait minutes between calls.
- **Next:** step 8 is waiting on jacob's external research into burnout and mental-load signals. When it arrives, turn each signal into concrete rules over the three ratings and the note, give options for each, then build them one at a time. Options offered for the wait (no answer yet): (A) small loose ends below, (B) an insights skeleton (`IInsightRule`, `InsightService`, `GET /api/insights`) without rules, (C) step 10 groundwork (background job host, expired-session cleanup). Recommended A, then C.
- **Loose ends:** check that Bruno sends the `Secure` refresh cookie over `http://localhost`; the Trivy exception in `server/.trivyignore.yaml` expires 2026-12-23 (merge Dependabot's base-image PR before then); step 9 is blocked until jacob decides the design.
- **Tooling gotchas:** VS Code may show stale analyzer errors (e.g. IDE0008 on `var`) after build-config changes; "Developer: Reload Window" fixes it, the command-line build is the source of truth. Running third-party linter containers locally (e.g. actionlint via `docker run`) may be blocked by the permission system; CI runs them anyway. GitHub job logs need a logged-in user (the `gh` CLI isn't installed), so failing CI steps are reproduced locally (e.g. Trivy against a local build).

## Known limitations

Track known limitations and possible future fixes in `redflags.md`. Add an entry whenever we knowingly choose a simpler option.

## Tools

- Editor: VS Code
- Bruno 4.3 in /Applications; REST Client extension (humao.rest-client) in VS Code

## Commands

Run these from `server/` (the local `dotnet-ef` tool only works inside that folder).

```bash
dotnet tool restore                                  # first time on a machine: installs dotnet-ef from dotnet-tools.json
cp .env.example .env                                 # first time: local config (git-ignored)

dotnet build                                         # build every project in ShootsNLadders.slnx
dotnet test                                          # run every test project (exit code 8 = zero tests ran)
dotnet format                                        # fix formatting and using order (CI fails if this would change anything)
dotnet run --project src/ShootsNLadders.Api          # start the API on http://localhost:5035
ASPNETCORE_ENVIRONMENT=Development docker compose up --build   # try the container setup locally on http://localhost:8080 (dev .env values need Development)

# Database migrations (files live in Infrastructure/Data/Migrations)
dotnet ef migrations add <Name> --project src/ShootsNLadders.Infrastructure --startup-project src/ShootsNLadders.Api --output-dir Data/Migrations
dotnet ef database update      --project src/ShootsNLadders.Infrastructure --startup-project src/ShootsNLadders.Api
```

The development database is `src/ShootsNLadders.Api/shootsnladders.db`: both `dotnet run --project ...` and the EF tools run from the Api project folder, so the relative path in `.env` resolves there.
