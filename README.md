# Task Management

Enterprise-style technical exercise: Clean Architecture + TDD Task Management API with a React SPA.

Project plan (all phases completed): [docs/PLAN.md](docs/PLAN.md)  
Demo / interview script (~5 min): [docs/DEMO_SCRIPT.md](docs/DEMO_SCRIPT.md)  
User story: [docs/USER_STORY.md](docs/USER_STORY.md)  
GenAI usage (prompt + validation): [docs/GENAI.md](docs/GENAI.md)

## Stack

- **.NET 10** ASP.NET Core Web API
- **Clean Architecture**: Domain, Application, Infrastructure, Api
- **ADO.NET** with `Microsoft.Data.Sqlite` (no EF Core, no Dapper, no MediatR)
- **Auth**: JWT access tokens (15 min) + rotating refresh tokens (7 days, hashed in DB)
- **Passwords**: BCrypt
- **Tests**: xUnit + Moq + FluentAssertions (unit + integration)
- **Frontend**: React + Vite + TypeScript

## Solution layout

```
TaskManagement.slnx
src/
  TaskManagement.Domain/
  TaskManagement.Application/
  TaskManagement.Infrastructure/
  TaskManagement.Api/
tests/
  TaskManagement.UnitTests/
  TaskManagement.IntegrationTests/
client/                 # React SPA
sql/
  schema.sql
  seed.sql
```

## Prerequisites

- .NET SDK 10+
- Node.js 20+ / npm

## Configure & run API

From the repository root:

```bash
dotnet restore TaskManagement.slnx
dotnet run --project src/TaskManagement.Api/TaskManagement.Api.csproj --launch-profile http
```

- API: http://localhost:5080 (root `/` redirects to Swagger)
- Swagger: http://localhost:5080/swagger
- Example login: `POST http://localhost:5080/api/auth/login`
- SQLite DB auto-created at `src/TaskManagement.Api/data/taskmanagement.db`
- Schema + seed applied on startup from `sql/schema.sql` and `sql/seed.sql`

### JWT signing key

`Jwt:SigningKey` is **not** stored in `appsettings.json`. For local Development it comes from [`appsettings.Development.json`](src/TaskManagement.Api/appsettings.Development.json). Override with env / user-secrets when needed:

```bash
export Jwt__SigningKey='your-local-dev-signing-key-at-least-32-chars'
# or
dotnet user-secrets set "Jwt:SigningKey" "your-local-dev-signing-key-at-least-32-chars" \
  --project src/TaskManagement.Api
```

Startup fails if the key is missing, shorter than 32 characters, or still set to the placeholder default outside Development.

### Seeded users

| Username | Password    | Email             |
|----------|-------------|-------------------|
| demo     | Password1!  | demo@example.com  |
| alice    | Password1!  | alice@example.com |

## Configure & run SPA

```bash
cd client
npm install
npm run dev
```

- SPA: http://localhost:5173
- API base URL: `VITE_API_BASE_URL` in `client/.env` (default `http://localhost:5080`)

## Docker (API)

```bash
docker compose up --build
```

- API: http://localhost:5080
- SQLite data persisted in `./data`
- Run the SPA on the host (`npm run dev`) against that API URL

## CI

GitHub Actions workflow: [`.github/workflows/ci.yml`](.github/workflows/ci.yml)

- Backend: `dotnet test TaskManagement.slnx`
- Frontend: `npm ci` + `npm run build` in `client/`

## Run tests

```bash
dotnet test TaskManagement.slnx
```

- **UnitTests**: Application services (Auth/Tasks) with mocked ports; Domain smoke tests; login lockout (~20)
- **IntegrationTests**: ADO.NET repositories against temp SQLite; API flows via `WebApplicationFactory` (~11)

### Why the data layer is integration-tested (not mocked)

The brief asks for tests across data access, business logic, and API. Business logic is unit-tested with mocked ports (`ITaskRepository`, etc.). The **data access layer** is covered by `SqliteRepositoryTests` against a real temp SQLite file instead of fakes:

- Repositories are thin ADO.NET: SQL text + `Parameters.AddWithValue` + manual `SqliteDataReader` mapping. Mocking `SqliteConnection`/`SqliteCommand` adds little signal and can green-pass broken SQL.
- A disposable DB per test class exercises schema, seed, CRUD mapping, and constraints the same way production code runs.
- API endpoint coverage still uses `WebApplicationFactory` (HTTP + JWT + ownership), so each layer has a deliberate test style rather than “unit test everything with mocks.”

## API endpoints

### Public

- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `POST /api/auth/logout`

### Protected (Bearer JWT + ownership)

- `GET /api/tasks`
- `GET /api/tasks/{id}`
- `POST /api/tasks`
- `PUT /api/tasks/{id}`
- `DELETE /api/tasks/{id}`

## Business rules (locked)

- Status values: `Todo`, `InProgress`, `Done` (any transition)
- Username 3–50 unique; Email unique; Password 8–100
- Title 1–200; Description optional ≤ 2000; DueDate optional (past allowed)
- Tasks hard-deleted; users only access their own tasks

## Security extras

- **JWT signing key**: supplied via Development config, env (`Jwt__SigningKey`), or user-secrets — validated at startup
- **Refresh rotation**: atomic revoke (`WHERE RevokedAt IS NULL`) so concurrent refreshes cannot fork two valid chains
- **Rate limiting**: 10 requests/minute per IP on `POST /api/auth/login` and `POST /api/auth/register`
- **Login lockout**: after 5 failed attempts for a username, lock for 5 minutes (in-memory)

## Architecture notes

- Domain has no outward dependencies
- Application depends only on Domain + abstractions
- Infrastructure implements repositories/security with explicit SQL and manual mapping
- Api wires DI, JWT, CORS (`http://localhost:5173`), rate limiting, and exception middleware

## Explicit non-goals / bans

Do **not** introduce:

- Entity Framework Core
- Dapper
- MediatR
