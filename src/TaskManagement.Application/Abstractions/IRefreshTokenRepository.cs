using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

public interface IRefreshTokenRepository
{
    Task CreateAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);
    Task<RefreshToken?> GetByTokenHashAsync(string tokenHash, CancellationToken cancellationToken = default);

    /// <summary>
    /// Atomically revokes an active refresh token. Returns false if the row was already revoked or missing.
    /// </summary>
    Task<bool> TryRevokeActiveAsync(RefreshToken refreshToken, CancellationToken cancellationToken = default);

    Task RevokeAllForUserAsync(string userId, CancellationToken cancellationToken = default);
}
