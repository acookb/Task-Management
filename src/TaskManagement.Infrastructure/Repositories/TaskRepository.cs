using Microsoft.Data.Sqlite;
using TaskManagement.Application.Abstractions;
using TaskManagement.Domain.Entities;
using TaskManagement.Domain.Enums;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.Infrastructure.Repositories;

public sealed class TaskRepository : ITaskRepository
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    public TaskRepository(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<TaskItem>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, UserId, Title, Description, Status, DueDate, CreatedAt, UpdatedAt
            FROM Tasks
            WHERE UserId = @UserId
            ORDER BY CreatedAt DESC;
            """;

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@UserId", userId);

        var items = new List<TaskItem>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(Map(reader));
        }

        return items;
    }

    public async Task<TaskItem?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, UserId, Title, Description, Status, DueDate, CreatedAt, UpdatedAt
            FROM Tasks
            WHERE Id = @Id;
            """;

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@Id", id);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return Map(reader);
    }

    public async Task CreateAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO Tasks (Id, UserId, Title, Description, Status, DueDate, CreatedAt, UpdatedAt)
            VALUES (@Id, @UserId, @Title, @Description, @Status, @DueDate, @CreatedAt, @UpdatedAt);
            """;

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        Bind(command, task);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task UpdateAsync(TaskItem task, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE Tasks
            SET Title = @Title,
                Description = @Description,
                Status = @Status,
                DueDate = @DueDate,
                UpdatedAt = @UpdatedAt
            WHERE Id = @Id AND UserId = @UserId;
            """;

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        Bind(command, task);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM Tasks WHERE Id = @Id;";

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@Id", id);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void Bind(SqliteCommand command, TaskItem task)
    {
        command.Parameters.AddWithValue("@Id", task.Id);
        command.Parameters.AddWithValue("@UserId", task.UserId);
        command.Parameters.AddWithValue("@Title", task.Title);
        command.Parameters.AddWithValue("@Description", (object?)task.Description ?? DBNull.Value);
        command.Parameters.AddWithValue("@Status", task.Status.ToString());
        command.Parameters.AddWithValue("@DueDate", task.DueDate.HasValue
            ? task.DueDate.Value.ToUniversalTime().ToString("O")
            : DBNull.Value);
        command.Parameters.AddWithValue("@CreatedAt", task.CreatedAt.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("@UpdatedAt", task.UpdatedAt.ToUniversalTime().ToString("O"));
    }

    private static TaskItem Map(SqliteDataReader reader) =>
        new()
        {
            Id = reader.GetString(0),
            UserId = reader.GetString(1),
            Title = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            Status = Enum.Parse<TaskItemStatus>(reader.GetString(4)),
            DueDate = reader.IsDBNull(5)
                ? null
                : DateTime.Parse(reader.GetString(5), null, System.Globalization.DateTimeStyles.RoundtripKind),
            CreatedAt = DateTime.Parse(reader.GetString(6), null, System.Globalization.DateTimeStyles.RoundtripKind),
            UpdatedAt = DateTime.Parse(reader.GetString(7), null, System.Globalization.DateTimeStyles.RoundtripKind)
        };
}
