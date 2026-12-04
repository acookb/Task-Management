using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using TaskManagement.Application.DTOs;
using TaskManagement.Domain.Enums;

namespace TaskManagement.IntegrationTests.Api;

public class AuthAndTasksApiTests : IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"tm-api-{Guid.NewGuid():N}.db");
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public Task InitializeAsync()
    {
        var root = FindRepoRoot();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = $"Data Source={_dbPath}",
                    ["Sql:SchemaPath"] = Path.Combine(root, "sql", "schema.sql"),
                    ["Sql:SeedPath"] = Path.Combine(root, "sql", "seed.sql"),
                    ["Jwt:SigningKey"] = "TaskManagement_Test_Signing_Key_Must_Be_At_Least_32!"
                });
            });
        });

        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        if (File.Exists(_dbPath))
        {
            File.Delete(_dbPath);
        }
    }

    [Fact]
    public async Task Login_Then_TaskCrud_Works_ForOwner()
    {
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("demo", "Password1!"));
        login.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        auth.Should().NotBeNull();

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        var create = await _client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest(
            "API task",
            "from integration test",
            TaskItemStatus.Todo,
            null));
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await create.Content.ReadFromJsonAsync<TaskDto>(JsonOptions);
        created.Should().NotBeNull();

        var list = await _client.GetFromJsonAsync<List<TaskDto>>("/api/tasks", JsonOptions);
        list.Should().Contain(t => t.Id == created!.Id);

        var update = await _client.PutAsJsonAsync($"/api/tasks/{created!.Id}", new UpdateTaskRequest(
            "API task updated",
            "done soon",
            TaskItemStatus.Done,
            null));
        update.StatusCode.Should().Be(HttpStatusCode.OK);

        var delete = await _client.DeleteAsync($"/api/tasks/{created.Id}");
        delete.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task GetTask_ReturnsNotFound_WhenNotOwner()
    {
        var demoLogin = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("demo", "Password1!"));
        var demoAuth = await demoLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", demoAuth!.AccessToken);
        var forbidden = await _client.GetAsync("/api/tasks/cccccccccccccccccccccccccccccccc");
        forbidden.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task UpdateAndDelete_ReturnNotFound_WhenNotOwner()
    {
        var demoLogin = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("demo", "Password1!"));
        var demoAuth = await demoLogin.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", demoAuth!.AccessToken);

        const string aliceTaskId = "cccccccccccccccccccccccccccccccc";
        var update = await _client.PutAsJsonAsync($"/api/tasks/{aliceTaskId}", new UpdateTaskRequest(
            "Hijack",
            "should fail",
            TaskItemStatus.Done,
            null));
        update.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var delete = await _client.DeleteAsync($"/api/tasks/{aliceTaskId}");
        delete.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetTasks_ReturnsUnauthorized_WithoutToken()
    {
        var response = await _client.GetAsync("/api/tasks");
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_ReturnsConflict_WhenUsernameTaken()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest(
            "demo",
            "another-demo@example.com",
            "Password1!"));

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Refresh_RotatesTokens()
    {
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("demo", "Password1!"));
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);

        var refresh = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth!.RefreshToken));
        refresh.StatusCode.Should().Be(HttpStatusCode.OK);
        var rotated = await refresh.Content.ReadFromJsonAsync<AuthResponse>(JsonOptions);
        rotated!.RefreshToken.Should().NotBe(auth.RefreshToken);

        var reuse = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(auth.RefreshToken));
        reuse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "sql", "schema.sql")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root with sql/schema.sql.");
    }
}
