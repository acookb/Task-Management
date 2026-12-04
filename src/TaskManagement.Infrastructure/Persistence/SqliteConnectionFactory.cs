using System.Data.Common;
using Microsoft.Data.Sqlite;
using TaskManagement.Application.Abstractions;

namespace TaskManagement.Infrastructure.Persistence;

public interface ISqliteConnectionFactory
{
    string ConnectionString { get; }
    DbConnection CreateConnection();
}

public sealed class SqliteConnectionFactory : ISqliteConnectionFactory
{
    public SqliteConnectionFactory(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("Connection string is required.", nameof(connectionString));
        }

        ConnectionString = connectionString;
    }

    public string ConnectionString { get; }

    public DbConnection CreateConnection() => new SqliteConnection(ConnectionString);
}

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
