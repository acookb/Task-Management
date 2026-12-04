using TaskManagement.Application.Abstractions;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Validation;
using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Services;

public sealed class AuthService
{
    private static readonly TimeSpan AccessTokenLifetime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(7);

    private readonly IUserRepository _userRepository;
    private readonly IRefreshTokenRepository _refreshTokenRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ITokenService _tokenService;
    private readonly IClock _clock;
    private readonly ILoginAttemptService _loginAttemptService;

    public AuthService(
        IUserRepository userRepository,
        IRefreshTokenRepository refreshTokenRepository,
        IPasswordHasher passwordHasher,
        ITokenService tokenService,
        IClock clock,
        ILoginAttemptService loginAttemptService)
    {
        _userRepository = userRepository;
        _refreshTokenRepository = refreshTokenRepository;
        _passwordHasher = passwordHasher;
        _tokenService = tokenService;
        _clock = clock;
        _loginAttemptService = loginAttemptService;
    }

    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        AuthValidators.ValidateUsername(request.Username);
        AuthValidators.ValidateEmail(request.Email);
        AuthValidators.ValidatePassword(request.Password);

        if (await _userRepository.GetByUsernameAsync(request.Username, cancellationToken) is not null)
        {
            throw new ConflictException("Username is already taken.");
        }

        if (await _userRepository.GetByEmailAsync(request.Email, cancellationToken) is not null)
        {
            throw new ConflictException("Email is already registered.");
        }

        var user = new User
        {
            Id = Guid.NewGuid().ToString("N"),
            Username = request.Username.Trim(),
            Email = request.Email.Trim(),
            PasswordHash = _passwordHasher.Hash(request.Password),
            CreatedAt = _clock.UtcNow
        };

        await _userRepository.CreateAsync(user, cancellationToken);
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        AuthValidators.ValidateUsername(request.Username);
        AuthValidators.ValidatePassword(request.Password);

        var username = request.Username.Trim();
        if (_loginAttemptService.IsLockedOut(username))
        {
            throw new TooManyRequestsException("Account is temporarily locked due to too many failed login attempts.");
        }

        var user = await _userRepository.GetByUsernameAsync(username, cancellationToken);
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            _loginAttemptService.RegisterFailedAttempt(username);
            throw new UnauthorizedAppException("Invalid username or password.");
        }

        _loginAttemptService.Reset(username);
        return await IssueTokensAsync(user, cancellationToken);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ValidationException("Refresh token is required.");
        }

        var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);
        var existing = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);
        if (existing is null || !existing.IsActive(_clock.UtcNow))
        {
            throw new UnauthorizedAppException("Invalid or expired refresh token.");
        }

        var user = await _userRepository.GetByIdAsync(existing.UserId, cancellationToken)
            ?? throw new UnauthorizedAppException("Invalid or expired refresh token.");

        return await IssueTokensAsync(user, cancellationToken, existing);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            throw new ValidationException("Refresh token is required.");
        }

        var tokenHash = _tokenService.HashRefreshToken(request.RefreshToken);
        var existing = await _refreshTokenRepository.GetByTokenHashAsync(tokenHash, cancellationToken);
        if (existing is null)
        {
            return;
        }

        if (existing.RevokedAt is null)
        {
            existing.RevokedAt = _clock.UtcNow;
            await _refreshTokenRepository.TryRevokeActiveAsync(existing, cancellationToken);
        }
    }

    private async Task<AuthResponse> IssueTokensAsync(
        User user,
        CancellationToken cancellationToken,
        RefreshToken? previousToken = null)
    {
        var accessToken = _tokenService.CreateAccessToken(user);
        var refreshTokenValue = _tokenService.CreateRefreshToken();
        var refreshToken = new RefreshToken
        {
            Id = Guid.NewGuid().ToString("N"),
            UserId = user.Id,
            TokenHash = _tokenService.HashRefreshToken(refreshTokenValue),
            ExpiresAt = _clock.UtcNow.Add(RefreshTokenLifetime),
            CreatedAt = _clock.UtcNow
        };

        if (previousToken is not null)
        {
            previousToken.RevokedAt = _clock.UtcNow;
            previousToken.ReplacedByTokenId = refreshToken.Id;
            var revoked = await _refreshTokenRepository.TryRevokeActiveAsync(previousToken, cancellationToken);
            if (!revoked)
            {
                throw new UnauthorizedAppException("Invalid or expired refresh token.");
            }
        }

        await _refreshTokenRepository.CreateAsync(refreshToken, cancellationToken);

        return new AuthResponse(
            accessToken,
            refreshTokenValue,
            _clock.UtcNow.Add(AccessTokenLifetime),
            user.Id,
            user.Username,
            user.Email);
    }
}
