# Task Management

Enterprise-style technical exercise: Clean Architecture + TDD Task Management API with a React SPA.

Project plan (all phases completed): [docs/PLAN.md](docs/PLAN.md)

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

## Run tests

```bash
dotnet test TaskManagement.slnx
```

- **UnitTests**: Application services (Auth/Tasks) with mocked ports; Domain smoke tests
- **IntegrationTests**: ADO.NET repositories against temp SQLite; API flows via `WebApplicationFactory`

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

## Architecture notes

- Domain has no outward dependencies
- Application depends only on Domain + abstractions
- Infrastructure implements repositories/security with explicit SQL and manual mapping
- Api wires DI, JWT, CORS (`http://localhost:5173`), and exception middleware

## Explicit non-goals / bans

Do **not** introduce:

- Entity Framework Core
- Dapper
- MediatR
