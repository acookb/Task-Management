using FluentAssertions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Repositories;

namespace TaskManagement.IntegrationTests.Repositories;

public class SqliteRepositoryTests : IAsyncLifetime
{
    private readonly string _dbPath;
    private readonly string _connectionString;
    private readonly SqliteConnectionFactory _factory;

    public SqliteRepositoryTests()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"tm-tests-{Guid.NewGuid():N}.db");
        _connectionString = $"Data Source={_dbPath}";
        _factory = new SqliteConnectionFactory(_connectionString);
    }

    public async Task InitializeAsync()
    {
        var root = FindRepoRoot();
        var initializer = new DatabaseInitializer(
            _factory,
            Path.Combine(root, "sql", "schema.sql"),
            Path.Combine(root, "sql", "seed.sql"));
        await initializer.InitializeAsync();
    }

    public Task DisposeAsync()
    {
        if (File.Exists(_dbPath))
        {
            File.Delete(_dbPath);
        }

        return Task.CompletedTask;
    }

    [Fact]
    public async Task UserRepository_CanReadSeededDemoUser()
    {
        var repo = new UserRepository(_factory);
        var user = await repo.GetByUsernameAsync("demo");

        user.Should().NotBeNull();
        user!.Email.Should().Be("demo@example.com");
    }

    [Fact]
    public async Task TaskRepository_CreateUpdateDelete_Works()
    {
        var tasks = new TaskRepository(_factory);
        var now = DateTime.UtcNow;
        var item = new TaskItem
        {
            Id = Guid.NewGuid().ToString("N"),
            UserId = "11111111111111111111111111111111",
            Title = "Integration task",
            Description = "Created in test",
            Status = TaskItemStatus.Todo,
            DueDate = null,
            CreatedAt = now,
            UpdatedAt = now
        };

        await tasks.CreateAsync(item);
        var loaded = await tasks.GetByIdAsync(item.Id);
        loaded.Should().NotBeNull();
        loaded!.Title.Should().Be("Integration task");

        loaded.Title = "Updated";
        loaded.Status = TaskItemStatus.Done;
        loaded.UpdatedAt = now.AddMinutes(1);
        await tasks.UpdateAsync(loaded);

        var updated = await tasks.GetByIdAsync(item.Id);
        updated!.Title.Should().Be("Updated");
        updated.Status.Should().Be(TaskItemStatus.Done);

        await tasks.DeleteAsync(item.Id);
        (await tasks.GetByIdAsync(item.Id)).Should().BeNull();
    }

    [Fact]
    public async Task TaskRepository_GetByUserId_ReturnsOnlyOwnedTasks()
    {
        var tasks = new TaskRepository(_factory);
        var demoTasks = await tasks.GetByUserIdAsync("11111111111111111111111111111111");

        demoTasks.Should().OnlyContain(t => t.UserId == "11111111111111111111111111111111");
        demoTasks.Should().Contain(t => t.Title == "Prepare demo");
    }

    [Fact]
    public async Task RefreshTokenRepository_CreateAndLookup_Works()
    {
        var repo = new RefreshTokenRepository(_factory);
        var token = new RefreshToken
        {
            Id = Guid.NewGuid().ToString("N"),
            UserId = "11111111111111111111111111111111",
            TokenHash = Guid.NewGuid().ToString("N"),
            ExpiresAt = DateTime.UtcNow.AddDays(7),
            CreatedAt = DateTime.UtcNow
        };

        await repo.CreateAsync(token);
        var loaded = await repo.GetByTokenHashAsync(token.TokenHash);
        loaded.Should().NotBeNull();
        loaded!.UserId.Should().Be(token.UserId);

        loaded.RevokedAt = DateTime.UtcNow;
        var firstRevoke = await repo.TryRevokeActiveAsync(loaded);
        firstRevoke.Should().BeTrue();
        var revoked = await repo.GetByTokenHashAsync(token.TokenHash);
        revoked!.RevokedAt.Should().NotBeNull();

        var secondRevoke = await repo.TryRevokeActiveAsync(loaded);
        secondRevoke.Should().BeFalse();
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "TaskManagement.slnx"))
                || File.Exists(Path.Combine(dir.FullName, "sql", "schema.sql")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root with sql/schema.sql.");
    }
}
