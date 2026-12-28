# LoanReconciliation

A full-stack loan reconciliation exception-handling console. When a loan's reported balance does not match the system-calculated balance, an exception is recorded; users filter exceptions by status, open a detail view, and resolve each one with a mandatory note. A resolved exception can be reopened with a note if further investigation is needed. Every resolution and reopen writes an audit record in the same transaction as the status change. Users can also add working notes to an exception and delete them; notes are user content, while the audit history is append-only and is never deleted. Access requires login: the API issues a JWT, and every endpoint except login and registration requires it. New users can register from the sign-up page; registration always creates a regular User account.

From the UI, users can also query a loan's current balance from LendFlow (a separate loan service) and submit a reported balance for comparison: a non-zero difference creates a new exception, while a zero difference creates nothing.

All data is fictional seed data.

## Live demo

**https://demo.freedomwinnie.com** — log in with `User1` / `User123!`, or register your own account. Try the loan check with loan ID 1 (balance $12,000.00) and a different reported balance to create an exception.

The demo runs on a small VPS behind Caddy (automatic HTTPS): the Angular build is served as static files, `/api` is reverse-proxied to the API container, and LendFlow runs alongside it. Both apps switch to SQLite for the demo via environment variables (`Database__Provider=Sqlite` with `EnsureCreated`, bypassing the SQL Server migrations; LendFlow via its database URL) — the same code runs on SQL Server / PostgreSQL locally, where the provider defaults are unchanged. Demo data resets by recreating the containers' volumes.

## Tech stack

- **Backend:** C# / ASP.NET Core Web API (.NET 10 LTS), EF Core 10, SQL Server 2022, Scalar API docs in development
- **Frontend:** Angular 22 (standalone components, signals), Angular Material, NgRx for list-page state, nginx in the container build
- **Infrastructure:** Docker Compose (SQL Server + API + web), multi-stage Dockerfiles
- **Tests:** xUnit (58 backend tests), Vitest (12 frontend tests)

## Quick start (Docker)

Prerequisite: Docker with Compose.

```powershell
Copy-Item .env.example .env   # then set MSSQL_SA_PASSWORD and JWT_KEY in .env

docker compose up --build
```

`JWT_KEY` is the JWT signing key; use a random string of at least 32 characters. It is injected into the API container as `Jwt__Key` and must not be committed.

Then open http://localhost:4200 and log in with a seeded demo account:

| Username | Password | Role |
|---|---|---|
| `Admin1` | `Admin123!` | Admin |
| `User1` | `User123!` | User |

You can also create your own account via **Sign up** on the login page; self-registration always creates a regular User account (Admin accounts are seeded only), then redirects to login. Both roles can view exceptions, resolve/reopen them, run loan checks, and add working notes. Deleting a working note is Admin-only; a regular user gets 403. The API is at http://localhost:5140/api/exceptions and requires the login token.

On first start the API waits for the SQL Server healthcheck, applies EF Core migrations, and seeds three demo exceptions: Id 1 and 2 are Open (ready to resolve from the UI), Id 3 is already Resolved with an audit record.

The loan check feature needs LendFlow running on the host at port 8000; the container API reaches it via `host.docker.internal`. If LendFlow is not running, check requests return 502 and the rest of the app works as usual.

```powershell
docker compose down       # stop containers, keep the data volume
docker compose down -v    # also delete the volume; next start reseeds
```

The SA password and JWT key live only in `.env`, which is git-ignored. SQL Server is exposed on host port 11434 for inspection with SSMS or sqlcmd.

## Local development

Prerequisites: .NET 10 SDK, Node.js, Angular CLI, and a reachable SQL Server.

Backend (connection string and JWT signing key via dotnet user-secrets, never committed):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1,11433;Database=LoanReconciliationDb;User Id=sa;Password=<your-password>;TrustServerCertificate=True" --project src\LoanReconciliation.Api
dotnet user-secrets set "Jwt:Key" "<random-string-at-least-32-characters>" --project src\LoanReconciliation.Api
dotnet run --project src\LoanReconciliation.Api --launch-profile http
```

Log in with the same seeded demo accounts as in the Docker quick start (`Admin1` / `Admin123!` or `User1` / `User123!`).

Frontend (separate terminal):

```powershell
cd frontend
npm.cmd install
ng.cmd serve
```

On Windows PowerShell, `npm.cmd` / `ng.cmd` avoid the script execution-policy block on the `.ps1` shims. Note the container API and a local `dotnet run` both use host port 5140, so stop one before starting the other. In development, interactive API docs are at http://localhost:5140/scalar.

## API

All endpoints except login and registration require an `Authorization: Bearer <token>` header; without a valid token they return 401.

| Method | Path | Description | Responses |
|---|---|---|---|
| POST | `/api/auth/register` | Register with JSON body `{ "username": "...", "password": "..." }` (username 3-50 characters, password at least 8); always creates a regular User account — any `role` field in the body is ignored. Returns no body; log in afterwards to get a token | 201 created / 400 invalid username or password / 409 username already exists |
| POST | `/api/auth/login` | Log in with JSON body `{ "username": "...", "password": "..." }`; returns `{ token, expiresAtUtc, username, role }` | 200 / 400 blank username or password / 401 invalid username or password |
| GET | `/api/exceptions` | Paged list of exceptions; optional `?status=Open` or `?status=Resolved` filter, `?page=1&pageSize=10` pagination. Returns `{ items, totalCount, page, pageSize }` | 200; 400 for an invalid status value or `pageSize` outside 1-100; 401 no/invalid token |
| GET | `/api/exceptions/{id}` | Single exception, including computed `differenceCents` | 200 / 401 / 404 |
| POST | `/api/exceptions/{id}/resolve` | Resolve with JSON body `{ "note": "...", "version": 0 }`, where `version` is the exception's current version from the detail response (optimistic concurrency) | 200 / 400 blank or over-long note / 401 / 404 / 409 already resolved or stale version |
| POST | `/api/exceptions/{id}/reopen` | Reopen a resolved exception with JSON body `{ "note": "...", "version": 1 }`; clears the resolution fields, history stays in the audit table | 200 / 400 blank or over-long note / 401 / 404 / 409 already open or stale version |
| GET | `/api/exceptions/{exceptionId}/audit` | Audit history for an exception, newest first; an exception with no audit records returns an empty array | 200 / 401 / 404 exception not found |
| GET | `/api/exceptions/{exceptionId}/notes` | Working notes for an exception, newest first; an exception with no notes returns an empty array | 200 / 401 / 404 exception not found |
| POST | `/api/exceptions/{exceptionId}/notes` | Add a working note with JSON body `{ "note": "..." }` | 201 note created / 400 blank or over-long note / 401 / 404 exception not found |
| DELETE | `/api/exceptions/{exceptionId}/notes/{noteId}` | Delete a working note (Admin only); a note that does not belong to the exception also returns 404 | 204 / 401 / 403 not an Admin / 404 note or exception not found |
| PATCH | `/api/exceptions/{exceptionId}/notes/{noteId}` | Edit a working note with JSON body `{ "note": "..." }`; only the note's author or an Admin can edit. The author never changes — the editor is recorded separately as `lastModifiedBy` | 204 / 400 blank note / 401 / 403 not the author or an Admin / 404 note or exception not found |
| POST | `/api/exceptions/check` | Compare a reported balance against LendFlow's calculated balance; JSON body `{ "loanId": 1, "reportedBalanceCents": 1190000 }`. Creates an exception only on a non-zero difference | 201 exception created / 200 balances match, nothing created / 401 / 404 loan not found in LendFlow / 502 upstream failure, no exception created |
| GET | `/api/loans/{id}` | Current LendFlow balance for a loan, converted to integer cents | 200 / 401 / 404 loan not found / 502 upstream failure |

## Tests

```powershell
dotnet test          # backend: 36 unit + 22 integration tests
cd frontend
ng.cmd test          # frontend: 12 Vitest tests
```

Backend unit tests call the controllers directly against an EF Core InMemory database and cover the difference calculation, queries, server-side pagination, and resolve/reopen state transitions (including that a duplicate resolve or reopen writes no extra audit row). The LendFlow check and loan-balance endpoints are tested with a fake `HttpMessageHandler` that returns canned upstream responses, covering exception creation, zero difference, loan-not-found, and upstream-error paths without a live LendFlow. Integration tests use `WebApplicationFactory` to run the full HTTP pipeline, verifying routing, JSON serialization, model binding, and status codes; they log in for a real token, and cover authentication and authorization end to end: login success, wrong password and unknown user both returning 401, a request without a token returning 401, and a regular (non-Admin) user deleting a working note returning 403. Registration is covered the same way: successful registration returning 201, a duplicate username returning 409, empty or too-short credentials returning 400, a newly registered user logging in and accessing the exception list, that user being forbidden from deleting a note, and a registration body smuggling in an Admin role still creating a regular User. Note editing is covered the same way: the author editing their own note returning 204, a non-author returning 403, an Admin edit leaving the original author still able to edit (the author never changes), a blank edit returning 400, and a note addressed under the wrong exception returning 404. Frontend tests use `HttpTestingController` to verify request URLs, query parameters, and request bodies without a live API.

## Design decisions

- **Money as integer cents.** Balances are stored as `long` cents with `Cents` in the field name, avoiding floating-point rounding. The difference keeps its sign (reported minus calculated); a zero difference creates no exception.
- **Derived values are not stored.** `DifferenceCents` is a computed property, excluded from the database mapping. One source of truth, no redundant column to drift out of sync.
- **Current state vs. history.** `Exceptions` holds current state; `AuditRecords` is an append-only history table. The foreign key uses `DeleteBehavior.Restrict`, so an exception with audit history cannot be deleted. Reopening clears the resolution fields on the exception because the audit record already holds that note and time as history.
- **Atomic status changes.** The status update and audit insert commit in a single `SaveChanges` transaction. A repeat resolve or reopen returns 409 Conflict (the request is valid but conflicts with current state), distinct from 400 for a malformed request.
- **Optimistic concurrency.** Each exception carries an integer `Version` concurrency token (chosen over SQL Server rowversion so the SQLite demo behaves identically). Resolve/reopen must send the version the client saw; EF puts it in the UPDATE's WHERE clause, and a stale version affects zero rows and returns 409 instead of silently overwriting someone else's change.
- **DTO at the boundary.** The resolve, reopen, and check endpoints accept dedicated request DTOs with validation attributes, preventing over-posting and keeping the API contract separate from the entity.
- **Upstream integration and failure handling.** Loan balances come from LendFlow through a dedicated `LendFlowClient` service; its base URL is configuration (`appsettings.json` locally, a Compose environment variable in containers), not code. Failures are handled in three layers — transport errors and timeouts, upstream status codes, and invalid payloads — and all map to 502 without creating an exception: an upstream outage must never fabricate reconciliation data. LendFlow's decimal balance is converted to integer cents exactly, never through `double`; sub-cent precision is rejected as an upstream data error rather than silently truncated. Repeat checks are append-only: each check with a difference records a new exception, keeping every reconciliation event traceable.
- **Server-side pagination.** The list endpoint pages in the database with `Skip`/`Take` and returns `totalCount` alongside the page, so the client only downloads one page. `pageSize` is capped at 100 to prevent pulling the whole table through the API.
- **UTC everywhere.** Timestamps are stored as UTC and serialized with the `Z` suffix; the frontend converts to local time for display.
- **State management by scale.** The list page uses classic NgRx (actions / reducer / effects / selectors) for shared, traceable state; the detail page keeps local state in signals.
- **Authentication and authorization.** Accounts are seeded demo users plus self-registration; the register DTO has no role field and the server always assigns the regular User role, so nobody can register themselves as Admin (Admin accounts are seeded or promoted out of band). A duplicate username returns 409, checked before insert and also caught from the unique index if two registrations race. Passwords are stored only as salted hashes via ASP.NET Core Identity's `PasswordHasher`, never in plain text. Login returns a JWT (HMAC-SHA256, 1-hour expiry) carrying username and role claims, signed with a key from configuration (user-secrets locally, an environment variable in containers). Controllers are covered by `[Authorize]`, and deleting a working note additionally requires the Admin role, so 401 means "not logged in" and 403 means "logged in but not allowed". Login failures return one generic message whether the username exists or not, so accounts cannot be enumerated from the response. Resolve/reopen audit records capture the acting username (`Actor`) from the token. On the frontend, an HTTP interceptor attaches the token to every request and redirects to the login page on 401, and a route guard sends unauthenticated visitors to login; the guard is only a UX layer — the API verifies the token signature on every request. The token is kept in `localStorage`, the standard SPA trade-off: simple and survives refresh, but readable by any injected script, so the short expiry limits exposure; a production app would weigh an httpOnly cookie instead.
- **Secrets out of source.** Local connection strings and the JWT signing key live in dotnet user-secrets; the container password and JWT key are injected from `.env` via environment variables.

## Project structure

```text
src/
  LoanReconciliation.Core/     Domain entities, enums, difference rule (no framework dependencies)
  LoanReconciliation.Api/      Controllers, DTOs, services (LendFlowClient), EF Core DbContext, migrations
  LoanReconciliation.Console/  Early prototype of the core rule
  Dockerfile                   Multi-stage backend build (context is src/, covering Core + Api)
tests/
  LoanReconciliation.Tests/    xUnit unit and integration tests
frontend/
  src/app/                     Angular app: login/sign-up pages, list page with loan check form (NgRx), detail/resolve/reopen page (signals), auth interceptor and route guard
  Dockerfile                   Node build stage, nginx runtime stage
  nginx.conf                   SPA fallback so deep links survive a refresh
compose.yaml                   sqlserver + api + web orchestration
```

## Known limitations and next steps

- Login and registration have no rate limiting or account lockout, so passwords can be retried indefinitely; a production deployment would add throttling. Registration returning 409 for a taken username also reveals that the account exists, the usual sign-up trade-off (login itself stays generic).
- JWTs cannot be revoked before their 1-hour expiry (no blacklist or refresh-token flow); logging out only discards the token on the client.
- Responses return the entity directly; a response DTO would decouple the contract further.
- Sorting and search are not implemented; the seed data set is intentionally small.
