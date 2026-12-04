using Microsoft.Data.Sqlite;

namespace TaskManagement.Infrastructure.Persistence;

public sealed class DatabaseInitializer
{
    private readonly ISqliteConnectionFactory _connectionFactory;
    private readonly string _schemaSqlPath;
    private readonly string _seedSqlPath;

    public DatabaseInitializer(
        ISqliteConnectionFactory connectionFactory,
        string schemaSqlPath,
        string seedSqlPath)
    {
        _connectionFactory = connectionFactory;
        _schemaSqlPath = schemaSqlPath;
        _seedSqlPath = seedSqlPath;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        EnsureDatabaseDirectory();

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        await ExecuteScriptAsync(connection, _schemaSqlPath, cancellationToken);
        await ExecuteScriptAsync(connection, _seedSqlPath, cancellationToken);
    }

    private void EnsureDatabaseDirectory()
    {
        var builder = new SqliteConnectionStringBuilder(_connectionFactory.ConnectionString);
        if (string.IsNullOrWhiteSpace(builder.DataSource) || builder.DataSource is ":memory:")
        {
            return;
        }

        var fullPath = Path.GetFullPath(builder.DataSource);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    private static async Task ExecuteScriptAsync(
        SqliteConnection connection,
        string scriptPath,
        CancellationToken cancellationToken)
    {
        if (!File.Exists(scriptPath))
        {
            throw new FileNotFoundException($"SQL script was not found at '{scriptPath}'.", scriptPath);
        }

        var script = await File.ReadAllTextAsync(scriptPath, cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = script;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
