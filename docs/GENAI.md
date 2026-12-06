# GenAI usage notes

How generative AI was used on this exercise, how suggestions were validated, and what was corrected. Prepared for the interview panel criterion on GenAI fluency.

## Prompt used (representative)

```text
Build a .NET 10 Clean Architecture Task Management solution (Domain, Application,
Infrastructure, Api) with TDD. Requirements:
- SQLite via Microsoft.Data.Sqlite ADO.NET only — NO EF Core, Dapper, or MediatR
- Entities: User (id, username, password hash, email), Task (title, description,
  status Todo|InProgress|Done, due_date, userId)
- Application services for auth (register/login + JWT access + rotating hashed
  refresh tokens) and task CRUD with ownership checks
- Business validation independent of Infrastructure and Api
- ASP.NET Core Web API: public /api/auth/* and [Authorize] /api/tasks/*
- Unit tests (xUnit + Moq + FluentAssertions) and integration tests against real SQLite
- React + Vite + TypeScript SPA for login/register and task CRUD
- Seed users demo/alice with Password1!; README with setup instructions
Drive implementation phase by phase with failing tests first.
```

## Sample AI output (representative first-pass)

Not a chat transcript dump — a condensed sample of what a typical first-pass looked like for task ownership. The idea (owner-only access) was right; the draft still needed cleanup before it shipped.

```csharp
// AI first-pass sketch — ownership check on get-by-id
public class TaskService
{
    private readonly ITaskRepository _tasks;
    // Draft often leaked infra types here (e.g. DbContext / IQueryable "for convenience")
    private readonly AppDbContext _db;

    public TaskService(ITaskRepository tasks, AppDbContext db)
    {
        _tasks = tasks;
        _db = db;
    }

    public async Task<TaskDto> GetTaskAsync(string userId, string taskId)
    {
        var task = await _tasks.GetByIdAsync(taskId);
        if (task is null)
            throw new NotFoundException("Task was not found.");

        // Correct intent; wrong status for non-owners (existence leak)
        if (task.UserId != userId)
            throw new ForbiddenException("Not your task.");

        return new TaskDto(task.Id, task.Title, task.Status);
    }
}
```

**Shipped vs draft:** final ownership lives in Application via `GetOwnedTaskAsync` in [`TaskService.cs`](../src/TaskManagement.Application/Services/TaskService.cs) (non-owner → same 404 as missing; no EF types). Persistence uses explicit ADO.NET + `Parameters.AddWithValue` in [`TaskRepository.cs`](../src/TaskManagement.Infrastructure/Repositories/TaskRepository.cs).

## How suggestions were validated

| Check | What we did |
|-------|-------------|
| Compiles / APIs real | `dotnet build`; reject invented EF/Dapper helpers or fake NuGet APIs |
| Ban list | Grep + architecture test for EF Core, Dapper, MediatR |
| Ownership | Integration test: demo cannot GET alice's task id → 404 |
| SQL injection | Only `Parameters.AddWithValue`; no string-concatenated SQL |
| Auth edge cases | Unit tests for conflict username, bad password, expired refresh, lockout |
| Runtime | Manual SPA login + CRUD; `dotnet test` (~31 tests) |
| Hallucinations | Diff AI suggestions against Microsoft.Data.Sqlite / ASP.NET Core docs |

## Corrections / improvements after AI drafts

1. **No ORM leakage** — replaced any EF-style suggestions with explicit ADO.NET + manual mapping.
2. **Ownership in the application layer** — 404 for non-owners enforced in `TaskService`, not only in controllers.
3. **Refresh tokens hashed** — store SHA-256 hashes, rotate on refresh, revoke on logout.
4. **Atomic refresh revoke** — `UPDATE ... WHERE RevokedAt IS NULL` so concurrent refresh cannot fork two valid chains.
5. **JWT signing key** — not committed as a production secret; Development uses env / Development config; startup validates length.
6. **Frontend refresh single-flight** — one in-flight refresh promise to avoid rotating the same token twice from parallel 401s.
7. **Rate limiting + login lockout** — added after core CRUD worked; treated as extras, not AI “must ship”.

## Edge cases handled deliberately

- Duplicate username/email → 409
- Invalid credentials → 401 (generic message)
- Locked account after repeated failures → 429
- Missing/expired/revoked refresh → 401
- Unauthorized task access → 404
- Validation failures (title length, username charset, password length) → 400
