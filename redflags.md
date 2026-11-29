# Red flags

Known limitations and possible future fixes. Each item: what we chose, why, and when to revisit.

## Entry total is computed at runtime, not in the database

- **Now:** `Total` (physical + mental + emotional) is a read-only property on the `Entry` entity, calculated in C# when read. It is not stored in the database.
- **Why:** simplest option, can never get out of sync with the three ratings.
- **Limitation:** the database cannot sort, filter or aggregate by total by itself (e.g. "days where total < 12" must be done in C# after loading entries).
- **Possible fix:** add a SQLite generated column with EF Core `HasComputedColumnSql("Physical + Mental + Emotional", stored: false)` in one migration. The API response does not need to change.
- **Revisit when:** insights (step 6) or graph queries need to filter/sort by total in SQL, or data grows large enough that loading entries into memory is slow.

## "Future date" check uses UTC today + 1 day, not the user's own time zone

- **Now:** the server rejects an entry whose date is after (UTC today + 1 day). The one-day margin means a user in any time zone (max UTC+14) can always log their own "today".
- **Why:** users and their time zones don't exist until step 5.
- **Limitation:** someone can log "tomorrow" a few hours early, and the rule isn't exact for anyone.
- **Possible fix:** store a time zone per user (e.g. `Europe/Vilnius`) and compare against that user's local today, using `TimeProvider` + `TimeZoneInfo`.
- **Revisit when:** step 5 (accounts) adds users.

## Note length is not enforced by the database

- **Now:** `EntryConfiguration` uses `HasMaxLength(500)` for `Note`, but SQLite ignores text lengths, so only the API's DTO validation stops notes longer than 500 characters.
- **Why:** kept to the standard one-line EF Core rule.
- **Limitation:** anything that writes to the database without going through the DTO (a bug, a future background job, a manual script) can store longer notes.
- **Possible fix:** add a check constraint `length(Note) <= 500` in `EntryConfiguration` and a migration.
- **Revisit when:** anything other than the API starts writing entries, or before moving to production.

## Rating check is one combined constraint

- **Now:** one check constraint `CK_Entries_Ratings` covers Physical, Mental and Emotional together.
- **Limitation:** if it fails, the database error doesn't say which rating was out of range. (Users normally get the DTO's specific error first, so this only affects debugging.)
- **Possible fix:** split into `CK_Entries_Physical`, `CK_Entries_Mental`, `CK_Entries_Emotional` with a migration.
- **Revisit when:** a check-constraint failure is ever hard to debug.

## No caching

- **Now:** every request reads straight from SQLite. Nothing is cached on the server or over HTTP.
- **Why:** a few users' data is a few thousand rows; indexed queries take well under a millisecond and the OS already keeps the database file in memory. Caching would add invalidation bugs (stale graphs after an edit) for no measurable gain.
- **Limitation:** heavier calculations (e.g. insights over months of data) are recomputed on every request.
- **Possible fix:** measure first, then cache only the slow calculation with the built-in `HybridCache` (or `IMemoryCache`) and clear that user's cache on every create/edit/delete. HTTP caching (ETags / Output Caching) is the next option to save mobile data.
- **Revisit when:** step 6 insights or the graph endpoint is measurably slow.

## Editing requires a separate create (no upsert)

- **Now:** `POST /api/entries` creates (409 if the day exists) and `PUT /api/entries/{date}` only replaces (404 if the day doesn't exist).
- **Why:** one clear meaning per method while learning; matches the REST norm when create and edit are separate.
- **Limitation:** a client must know whether a day already exists to pick POST or PUT. Retrying after a lost connection isn't automatically safe for creates.
- **Possible fix:** make `PUT /api/entries/{date}` an upsert (create-or-replace), which is idempotent and safe to retry.
- **Revisit when:** step 10 (offline logging), where the phone queues saves and retries them when it reconnects.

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

- **Now (planned, step 5):** notes and ratings are encrypted in the database, but the server holds the keys and decrypts them.
- **Why:** keeps server-side validation, insights and ML.NET possible; no data loss when a user forgets their password.
- **Limitation:** someone with root on the server and access to the keys (i.e. the admin) can still decrypt. Dates are plain text, so *when* someone logged is visible. Rating ranges can't be enforced by a database check constraint on ciphertext; only C# validation guards them.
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
- **Revisit when:** step 7 adds background workers.

## No per-account lockout

- **Now:** failed logins are only limited per IP (5/min). Identity's account lockout is off.
- **Why:** nobody can lock a friend out on purpose, and no lockout message reveals which usernames exist.
- **Limitation:** a distributed attack (many IPs) can keep guessing one account's password. Password rules are still Identity's defaults.
- **Possible fix:** a strong minimum password length (to be discussed), or per-account growing delays instead of a hard lock.
- **Revisit when:** deciding password rules, or before exposing the server publicly (step 9).

## Invite codes never expire

- **Now:** an unused invite stays valid until it's used or the admin revokes it.
- **Why:** friends may take a while to sign up; codes are single-use, hashed and revocable.
- **Limitation:** a forgotten, leaked code still lets one stranger register.
- **Possible fix:** an `ExpiresAt` set from config (e.g. 7 days), or periodically revoking old unused invites from the admin list.
- **Revisit when:** invites are shared more widely than direct messages to friends.
