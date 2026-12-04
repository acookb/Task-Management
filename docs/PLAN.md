# Task Management — Plan de solución (iterativo)

**Estado general:** COMPLETADO (Fases 0–6)  
**Última actualización:** 2026-12-03

## Checklist de fases

- [x] **Fase 0** — Solution skeleton `net10.0` + Domain entities/enums + Application ports + test projects
- [x] **Fase 1** — TDD `AuthService` (register/login/refresh/logout) + self-validation
- [x] **Fase 2** — TDD `TaskService` CRUD + ownership + self-validation
- [x] **Fase 3** — ADO.NET SQLite repos + schema/seed + IntegrationTests + self-validation
- [x] **Fase 4** — ASP.NET Api JWT/CORS/controllers + endpoint tests + DB auto-init
- [x] **Fase 5** — React Vite TS SPA (auth + tasks CRUD responsive)
- [x] **Fase 6** — README completo + self-validation global final

## Decisiones bloqueadas

| Área | Decisión |
|------|----------|
| Auth | JWT access + refresh rotativo |
| Password | BCrypt (`BCrypt.Net-Next`) |
| Authz | `[Authorize]` + ownership por `UserId` (sin roles) |
| DB | SQLite + `Microsoft.Data.Sqlite` |
| Ids / Status | `TEXT` GUID; Status `Todo` \| `InProgress` \| `Done` (cualquier transición) |
| Schema | Auto-init al arranque + scripts `.sql` versionados |
| Validaciones | Username 3–50 único; Email válido único; Password 8–100; Title 1–200; Description ≤2000 opcional; DueDate opcional (pasada OK) |
| Delete | Hard delete |
| Solución | `Domain`, `Application`, `Infrastructure`, `Api`, `UnitTests`, `IntegrationTests` |
| Tests | xUnit + Moq + FluentAssertions; repos con SQLite real; Application/API con mocks |
| Frontend | React + Vite + TypeScript |
| Runtime | `net10.0` |
| Idioma | Inglés (código, API, README) |
| Refresh | Tabla `RefreshTokens` con hash, expiry, revoke, rotación |

**Defaults:** access token **15 min**; refresh **7 días**; refresh guardado como **hash**; CORS `http://localhost:5173`.

## Arquitectura

```mermaid
flowchart TB
  subgraph presentation [Presentation]
    Spa[React_Vite_TS]
    Api[TaskManagement.Api]
  end
  subgraph application [Application]
    AuthSvc[AuthService]
    TaskSvc[TaskService]
    Ports[Repository_and_Token_Abstractions]
  end
  subgraph domain [Domain]
    Entities[User_TaskItem_RefreshToken]
    Enums[TaskItemStatus]
  end
  subgraph infrastructure [Infrastructure]
    Sqlite[SqliteConnectionFactory]
    Repos[AdoNet_Repositories]
    Scripts[schema.sql_seed.sql]
    Jwt[JwtTokenService]
    Bcrypt[BcryptPasswordHasher]
  end
  Spa -->|REST_JSON| Api
  Api --> AuthSvc
  Api --> TaskSvc
  AuthSvc --> Ports
  TaskSvc --> Ports
  Ports -.->|implemented_by| Repos
  Repos --> Sqlite
  Sqlite --> Scripts
  AuthSvc --> Jwt
  AuthSvc --> Bcrypt
  AuthSvc --> Entities
  TaskSvc --> Entities
```

**Regla DIP:** Domain no referencia a nadie. Application solo conoce Domain + interfaces. Infrastructure implementa interfaces. Api solo orquesta y registra DI.  
**Prohibido:** EF Core, Dapper, MediatR.

## Estructura de solución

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
client/
sql/
  schema.sql
  seed.sql
docs/
  PLAN.md
README.md
```

## Esquema SQLite

- **Users:** `Id`, `Username`, `PasswordHash`, `Email`, `CreatedAt`
- **Tasks:** `Id`, `UserId` FK, `Title`, `Description`, `Status`, `DueDate`, `CreatedAt`, `UpdatedAt`
- **RefreshTokens:** `Id`, `UserId` FK, `TokenHash`, `ExpiresAt`, `CreatedAt`, `RevokedAt`, `ReplacedByTokenId`

## API

Públicos:

- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `POST /api/auth/logout`

Protegidos (JWT + ownership):

- `GET/POST /api/tasks`
- `GET/PUT/DELETE /api/tasks/{id}`

## Metodología (TDD)

1. Red — test que falla
2. Green — código mínimo
3. Refactor
4. Self-validation (DIP, no ORM, happy/edge, async/DI/IDisposable)
5. Siguiente fase

## Detalle por fase (todas hechas)

### Fase 0 — Skeleton + Domain

- [x] Solution/proyectos `net10.0` y referencias Clean Architecture
- [x] Entidades/enums Domain + interfaces Application
- [x] Smoke tests Domain
- [x] Self-validation

### Fase 1 — Application Auth

- [x] Tests register/login/refresh/logout (feliz + edge)
- [x] `AuthService` con mocks
- [x] Self-validation

### Fase 2 — Application Tasks

- [x] Tests CRUD + ownership + validaciones
- [x] `TaskService`
- [x] Self-validation

### Fase 3 — Infrastructure ADO.NET

- [x] `schema.sql` / `seed.sql`
- [x] Repositorios SQL explícito + mapeo manual
- [x] IntegrationTests SQLite
- [x] Verificación cero EF/Dapper/MediatR
- [x] Self-validation

### Fase 4 — Api + JWT

- [x] Controllers, JWT Bearer, CORS, exception middleware
- [x] Integration tests de endpoints
- [x] Auto-init DB + seed al arranque
- [x] Self-validation

### Fase 5 — React SPA

- [x] Login/Register
- [x] CRUD Tasks
- [x] Refresh silencioso
- [x] Layout responsivo

### Fase 6 — README + cierre

- [x] README de setup/run/tests/seed/arquitectura
- [x] Self-validation global (31 tests passing: 20 unit + 11 integration)

## Posibles siguientes pasos (fuera del plan original)

- [x] Guion de demo / entrevista (5 min) — ver [DEMO_SCRIPT.md](DEMO_SCRIPT.md)
- [x] CI (`dotnet test` + `npm run build`) — [`.github/workflows/ci.yml`](../.github/workflows/ci.yml)
- [x] Dockerfile / compose — `Dockerfile` + `docker-compose.yml`
- [x] Rate limiting / lockout en login — 10/min por IP; lockout 5 fallos / 5 min
