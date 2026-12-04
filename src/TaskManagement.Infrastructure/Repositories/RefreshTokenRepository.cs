using Microsoft.Data.Sqlite;
using TaskManagement.Application.Abstractions;
using TaskManagement.Domain.Entities;
using TaskManagement.Infrastructure.Persistence;

namespace TaskManagement.Infrastructure.Repositories;

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly ISqliteConnectionFactory _connectionFactory;

    public RefreshTokenRepository(ISqliteConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task CreateAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO RefreshTokens (Id, UserId, TokenHash, ExpiresAt, CreatedAt, RevokedAt, ReplacedByTokenId)
            VALUES (@Id, @UserId, @TokenHash, @ExpiresAt, @CreatedAt, @RevokedAt, @ReplacedByTokenId);
            """;

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        Bind(command, refreshToken);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT Id, UserId, TokenHash, ExpiresAt, CreatedAt, RevokedAt, ReplacedByTokenId
            FROM RefreshTokens
            WHERE TokenHash = @TokenHash;
            """;

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@TokenHash", tokenHash);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return Map(reader);
    }

    public async Task<bool> TryRevokeActiveAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE RefreshTokens
            SET RevokedAt = @RevokedAt,
                ReplacedByTokenId = @ReplacedByTokenId
            WHERE Id = @Id AND RevokedAt IS NULL;
            """;

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@Id", refreshToken.Id);
        command.Parameters.AddWithValue("@RevokedAt", refreshToken.RevokedAt.HasValue
            ? refreshToken.RevokedAt.Value.ToUniversalTime().ToString("O")
            : DBNull.Value);
        command.Parameters.AddWithValue("@ReplacedByTokenId", (object?)refreshToken.ReplacedByTokenId ?? DBNull.Value);
        var affected = await command.ExecuteNonQueryAsync(cancellationToken);
        return affected > 0;
    }

    public async Task RevokeAllForUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        const string sql = """
            UPDATE RefreshTokens
            SET RevokedAt = @RevokedAt
            WHERE UserId = @UserId AND RevokedAt IS NULL;
            """;

        await using var connection = (SqliteConnection)_connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddWithValue("@UserId", userId);
        command.Parameters.AddWithValue("@RevokedAt", DateTime.UtcNow.ToString("O"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void Bind(SqliteCommand command, RefreshToken refreshToken)
    {
        command.Parameters.AddWithValue("@Id", refreshToken.Id);
        command.Parameters.AddWithValue("@UserId", refreshToken.UserId);
        command.Parameters.AddWithValue("@TokenHash", refreshToken.TokenHash);
        command.Parameters.AddWithValue("@ExpiresAt", refreshToken.ExpiresAt.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("@CreatedAt", refreshToken.CreatedAt.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("@RevokedAt", refreshToken.RevokedAt.HasValue
            ? refreshToken.RevokedAt.Value.ToUniversalTime().ToString("O")
            : DBNull.Value);
        command.Parameters.AddWithValue("@ReplacedByTokenId", (object?)refreshToken.ReplacedByTokenId ?? DBNull.Value);
    }

    private static RefreshToken Map(SqliteDataReader reader) =>
        new()
        {
            Id = reader.GetString(0),
            UserId = reader.GetString(1),
            TokenHash = reader.GetString(2),
            ExpiresAt = DateTime.Parse(reader.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind),
            CreatedAt = DateTime.Parse(reader.GetString(4), null, System.Globalization.DateTimeStyles.RoundtripKind),
            RevokedAt = reader.IsDBNull(5)
                ? null
                : DateTime.Parse(reader.GetString(5), null, System.Globalization.DateTimeStyles.RoundtripKind),
            ReplacedByTokenId = reader.IsDBNull(6) ? null : reader.GetString(6)
        };
}
