# LoanReconciliation

A full-stack loan reconciliation exception-handling console. When a loan's reported balance does not match the system-calculated balance, an exception is recorded; users filter exceptions by status, open a detail view, and resolve each one with a mandatory note. A resolved exception can be reopened with a note if further investigation is needed. Every resolution and reopen writes an audit record in the same transaction as the status change.

All data is fictional seed data.

## Tech stack

- **Backend:** C# / ASP.NET Core Web API (.NET 10 LTS), EF Core 10, SQL Server 2022, Scalar API docs in development
- **Frontend:** Angular 22 (standalone components, signals), Angular Material, NgRx for list-page state, nginx in the container build
- **Infrastructure:** Docker Compose (SQL Server + API + web), multi-stage Dockerfiles
- **Tests:** xUnit (20 backend tests), Vitest (6 frontend tests)

## Quick start (Docker)

Prerequisite: Docker with Compose.

```powershell
Copy-Item .env.example .env   # then set MSSQL_SA_PASSWORD in .env

docker compose up --build
```

Then open http://localhost:4200. The API is at http://localhost:5140/api/exceptions.

On first start the API waits for the SQL Server healthcheck, applies EF Core migrations, and seeds three demo exceptions: Id 1 and 2 are Open (ready to resolve from the UI), Id 3 is already Resolved with an audit record.

```powershell
docker compose down       # stop containers, keep the data volume
docker compose down -v    # also delete the volume; next start reseeds
```

The SA password lives only in `.env`, which is git-ignored. SQL Server is exposed on host port 11434 for inspection with SSMS or sqlcmd.

## Local development

Prerequisites: .NET 10 SDK, Node.js, Angular CLI, and a reachable SQL Server.

Backend (connection string via dotnet user-secrets, never committed):

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1,11433;Database=LoanReconciliationDb;User Id=sa;Password=<your-password>;TrustServerCertificate=True" --project src\LoanReconciliation.Api
dotnet run --project src\LoanReconciliation.Api --launch-profile http
```

Frontend (separate terminal):

```powershell
cd frontend
npm.cmd install
ng.cmd serve
```

On Windows PowerShell, `npm.cmd` / `ng.cmd` avoid the script execution-policy block on the `.ps1` shims. Note the container API and a local `dotnet run` both use host port 5140, so stop one before starting the other. In development, interactive API docs are at http://localhost:5140/scalar.

## API

| Method | Path | Description | Responses |
|---|---|---|---|
| GET | `/api/exceptions` | List exceptions; optional `?status=Open` or `?status=Resolved` filter | 200; 400 for an invalid status value |
| GET | `/api/exceptions/{id}` | Single exception, including computed `differenceCents` | 200 / 404 |
| POST | `/api/exceptions/{id}/resolve` | Resolve with JSON body `{ "note": "..." }` | 200 / 400 blank or over-long note / 404 / 409 already resolved |
| POST | `/api/exceptions/{id}/reopen` | Reopen a resolved exception with JSON body `{ "note": "..." }`; clears the resolution fields, history stays in the audit table | 200 / 400 blank or over-long note / 404 / 409 already open |

## Tests

```powershell
dotnet test          # backend: 16 unit + 4 integration tests
cd frontend
ng.cmd test          # frontend: 6 Vitest tests
```

Backend unit tests call the controller directly against an EF Core InMemory database and cover the difference calculation, queries, and resolve/reopen state transitions (including that a duplicate resolve or reopen writes no extra audit row). Integration tests use `WebApplicationFactory` to run the full HTTP pipeline, verifying routing, JSON serialization, model binding, and status codes. Frontend tests use `HttpTestingController` to verify request URLs, query parameters, and request bodies without a live API.

## Design decisions

- **Money as integer cents.** Balances are stored as `long` cents with `Cents` in the field name, avoiding floating-point rounding. The difference keeps its sign (reported minus calculated); a zero difference creates no exception.
- **Derived values are not stored.** `DifferenceCents` is a computed property, excluded from the database mapping. One source of truth, no redundant column to drift out of sync.
- **Current state vs. history.** `Exceptions` holds current state; `AuditRecords` is an append-only history table. The foreign key uses `DeleteBehavior.Restrict`, so an exception with audit history cannot be deleted. Reopening clears the resolution fields on the exception because the audit record already holds that note and time as history.
- **Atomic status changes.** The status update and audit insert commit in a single `SaveChanges` transaction. A repeat resolve or reopen returns 409 Conflict (the request is valid but conflicts with current state), distinct from 400 for a malformed request.
- **DTO at the boundary.** The resolve and reopen endpoints accept dedicated request DTOs with validation attributes, preventing over-posting and keeping the API contract separate from the entity.
- **UTC everywhere.** Timestamps are stored as UTC and serialized with the `Z` suffix; the frontend converts to local time for display.
- **State management by scale.** The list page uses classic NgRx (actions / reducer / effects / selectors) for shared, traceable state; the detail page keeps local state in signals.
- **Secrets out of source.** Local connection strings live in dotnet user-secrets; the container password is injected from `.env` via environment variables.

## Project structure

```text
src/
  LoanReconciliation.Core/     Domain entities, enums, difference rule (no framework dependencies)
  LoanReconciliation.Api/      Controllers, DTOs, EF Core DbContext, migrations
  LoanReconciliation.Console/  Early prototype of the core rule
  Dockerfile                   Multi-stage backend build (context is src/, covering Core + Api)
tests/
  LoanReconciliation.Tests/    xUnit unit and integration tests
frontend/
  src/app/                     Angular app: list page (NgRx), detail/resolve/reopen page (signals)
  Dockerfile                   Node build stage, nginx runtime stage
  nginx.conf                   SPA fallback so deep links survive a refresh
compose.yaml                   sqlserver + api + web orchestration
```

## Known limitations and next steps

- Concurrent resolves are not yet guarded by optimistic concurrency; sequential duplicate resolves return 409, but two simultaneous requests could both pass the Open check. Planned fix: a rowversion token or conditional update.
- No authentication yet, so audit records do not capture who resolved or reopened an exception, and there is no audit-history view.
- Responses return the entity directly; a response DTO would decouple the contract further.
- List pagination, sorting, and search are not implemented; the seed data set is intentionally small.
