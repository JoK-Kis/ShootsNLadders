# Red flags

Known limitations and possible future fixes. Each item: what we chose, why, and when to revisit.

## Entry total is computed at runtime, not in the database

- **Now:** `Total` (physical + mental + emotional) is a read-only property on the `Entry` entity, calculated in C# when read. It is not stored in the database.
- **Why:** simplest option, can never get out of sync with the three ratings.
- **Limitation:** the database cannot sort, filter or aggregate by total by itself (e.g. "days where total < 12" must be done in C# after loading entries).
- **Possible fix:** add a SQLite generated column with EF Core `HasComputedColumnSql("Physical + Mental + Emotional", stored: false)` in one migration. The API response does not need to change.
- **Revisit when:** insights (step 8) or graph queries need to filter/sort by total in SQL, or data grows large enough that loading entries into memory is slow.

## Note length is only checked by the DTO

- **Now:** notes are encrypted (stored as BLOBs), so the database can't check their length; only the API's DTO validation stops notes longer than 500 characters. Ratings are checked twice (DTO and `EntryService`), notes only once.
- **Why:** a database check constraint can't read ciphertext.
- **Limitation:** anything that writes entries without the DTO (a bug, a future background job) can store longer notes.
- **Possible fix:** add a note-length check to `EntryService` next to the rating check.
- **Revisit when:** anything other than the API starts writing entries.

## No caching

- **Now:** every request reads straight from SQLite. Nothing is cached on the server or over HTTP.
- **Why:** a few users' data is a few thousand rows; indexed queries take well under a millisecond and the OS already keeps the database file in memory. Caching would add invalidation bugs (stale graphs after an edit) for no measurable gain.
- **Limitation:** heavier calculations (e.g. insights over months of data) are recomputed on every request.
- **Possible fix:** measure first, then cache only the slow calculation with the built-in `HybridCache` (or `IMemoryCache`) and clear that user's cache on every create/edit/delete. HTTP caching (ETags / Output Caching) is the next option to save mobile data.
- **Revisit when:** step 8 insights or the graph endpoint is measurably slow.

## Editing requires a separate create (no upsert)

- **Now:** `POST /api/entries` creates (409 if the day exists) and `PUT /api/entries/{date}` only replaces (404 if the day doesn't exist).
- **Why:** one clear meaning per method while learning; matches the REST norm when create and edit are separate.
- **Limitation:** a client must know whether a day already exists to pick POST or PUT. Retrying after a lost connection isn't automatically safe for creates.
- **Possible fix:** make `PUT /api/entries/{date}` an upsert (create-or-replace), which is idempotent and safe to retry.
- **Revisit when:** step 12 (offline logging), where the phone queues saves and retries them when it reconnects.

## Delete loads the entry first

- **Now:** `DeleteAsync` loads the entry (SELECT), stages `Remove`, then saves (DELETE): two SQL statements.
- **Why:** keeps the Unit of Work rule (repositories only stage, services save once) and gives a natural 404 when nothing is found.
- **Limitation:** one extra round trip per delete.
- **Possible fix:** EF Core's built-in `ExecuteDeleteAsync` (one statement; returns rows affected, 0 → 404). It runs immediately and bypasses the change tracker and `SaveChangesAsync`.
- **Revisit when:** bulk deletes are needed (e.g. deleting a user's account in step 5) or deletes are measurably slow.

## No maximum date range

- **Now:** `GET /api/entries?from=&to=` has no limit on the span; no parameters returns all history.
- **Why:** the frontend needs "all history"; a few users' data is tiny (a year is 365 rows per user).
- **Limitation:** response size grows with history.
- **Possible fix:** paging, or weekly/monthly averages for long ranges.
- **Revisit when:** all-history graphs feel slow on a phone.

## Encryption is not zero-knowledge

- **Now:** notes and ratings are encrypted in the database, but the server holds the keys and decrypts them.
- **Why:** keeps server-side validation, insights and ML.NET possible; no data loss when a user forgets their password.
- **Limitation:** someone with root on the server and access to the keys (i.e. the admin) can still decrypt. Dates are plain text, so *when* someone logged is visible. Rating ranges can't be enforced by a database check constraint on ciphertext; the DTO and `EntryService` check them instead.
- **Possible fix:** end-to-end encryption with a key derived from the user's password (server stores only ciphertext), at the cost of server-side insights and password-loss recovery.
- **Revisit when:** users need a technical guarantee rather than a policy promise.

## No grace period for concurrent refreshes

- **Now:** a refresh token works exactly once. If two refreshes send the same token at the same time, the second looks like a replay and the session is revoked.
- **Why:** strict reuse detection; the frontend makes sure only one refresh runs at a time.
- **Limitation:** two separate browser tabs refreshing together can log the user out.
- **Possible fix:** also accept the previous secret for ~30 seconds after a rotation (`PreviousSecretHash` + `RotatedAt` columns).
- **Revisit when:** users report unexpected logouts.

## Expired sessions are never deleted

- **Now:** expired or revoked `UserSession` rows stay in the database.
- **Why:** roughly one row per login per 30 days; harmless at our size.
- **Limitation:** the table grows slowly forever.
- **Possible fix:** a background job that deletes sessions expired or revoked more than N days ago.
- **Revisit when:** step 10 adds background workers.

## No per-account lockout

- **Now:** failed logins are only limited per IP (5/min). Identity's account lockout is off.
- **Why:** nobody can lock a friend out on purpose, and no lockout message reveals which usernames exist.
- **Limitation:** a distributed attack (many IPs) can keep guessing one account's password. Mitigated by the password rules (12+ characters, common passwords rejected).
- **Possible fix:** per-account growing delays instead of a hard lock, or a second factor.
- **Revisit when:** before exposing the server publicly (step 11).

## Invite codes never expire

- **Now:** an unused invite stays valid until it's used or the admin revokes it.
- **Why:** friends may take a while to sign up; codes are single-use, hashed and revocable.
- **Limitation:** a forgotten, leaked code still lets one stranger register.
- **Possible fix:** an `ExpiresAt` set from config (e.g. 7 days), or periodically revoking old unused invites from the admin list.
- **Revisit when:** invites are shared more widely than direct messages to friends.

## Secrets live in environment variables

- **Now:** `Jwt__SigningKey` and `Encryption__Key` come from `.env` (environment variables).
- **Why:** simple and identical in development and Docker.
- **Limitation:** on the server, anyone with Docker access can read them with `docker inspect`.
- **Possible fix:** Docker secrets (files under `/run/secrets/`), with the app reading the key from a file path.
- **Revisit when:** step 11 (deployment).

## Data Protection keys are not persisted

- **Now:** ASP.NET Core registers Data Protection by default and keeps its keys inside the container (`/home/app/.aspnet/DataProtection-Keys`), so they are lost on every rebuild. The container logs a warning about it.
- **Why:** nothing we use depends on them: no auth cookies, no antiforgery, no Identity reset tokens. Access tokens are JWTs signed with our own key, refresh tokens and codes are our own hashed values.
- **Limitation:** anything added later that relies on Data Protection (cookie auth, Identity tokens, `IDataProtector`) would silently break after each deploy.
- **Possible fix:** `AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo("/data/keys"))` on the data volume (and protect the keys at rest).
- **Revisit when:** a feature starts using Data Protection.

## Temporary Trivy exception for a base-image CVE

- **Now:** `server/.trivyignore.yaml` ignores CVE-2026-136270 (libc6, HIGH) until 2026-12-23.
- **Why:** it's in Microsoft's `aspnet:11.0-resolute-chiseled-extra` base image; Ubuntu has a fix but Microsoft hadn't republished the image yet. Exploiting it needs control of the container's environment variables.
- **Limitation:** a known HIGH ships in the image until the base image is rebuilt.
- **Possible fix:** merge the Dependabot docker PR (or rebuild) once Microsoft publishes the fixed image, then delete the entry.
- **Revisit when:** 2026-12-23 at the latest: CI starts failing again on its own when the exception expires.

## Access-token expiry can't be tested end to end

- **Now:** integration tests check the issued JWT's `exp − iat` (10 minutes) instead of waiting for the server to reject an expired token.
- **Why:** JWT validation in Microsoft.IdentityModel always reads the real system clock (its `TimeProvider` property is internal), so a `FakeTimeProvider` can't move it.
- **Limitation:** the rejection itself is trusted library behaviour, not covered by our tests.
- **Possible fix:** a custom `TokenValidationParameters.LifetimeValidator` that reads the injected `TimeProvider` (replaces library security code with our own, so it was rejected for now).
- **Revisit when:** the library makes `TimeProvider` public.

## Direct reference to Microsoft.Bcl.Cryptography

- **Now:** `Infrastructure.csproj` references `Microsoft.Bcl.Cryptography` 11.0.1 directly, although our code never uses it.
- **Why:** `Microsoft.IdentityModel.Tokens` (up to 8.25.0) only asks for `>= 10.0.2`, and 10.0.2 has a HIGH JSON denial-of-service advisory (GHSA-jhxf-6qff-p2jg) that fails restore under our NuGet audit. The direct reference forces the fixed version.
- **Limitation:** we pin a package we don't call; it can fall behind or outlive the reason for it.
- **Possible fix:** remove the reference once `Microsoft.IdentityModel.Tokens` requires a fixed version (check with `dotnet nuget why src/ShootsNLadders.Infrastructure Microsoft.Bcl.Cryptography`), or move to Central Package Management with transitive pinning if more pins pile up.
- **Revisit when:** Dependabot bumps `Microsoft.IdentityModel.JsonWebTokens`.
