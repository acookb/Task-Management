using FluentAssertions;
using Moq;
using TaskManagement.Application.Abstractions;
using TaskManagement.Application.DTOs;
using TaskManagement.Application.Exceptions;
using TaskManagement.Application.Services;
using TaskManagement.Domain.Entities;

namespace TaskManagement.UnitTests.Application;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IRefreshTokenRepository> _refreshTokens = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<ITokenService> _tokenService = new();
    private readonly Mock<IClock> _clock = new();
    private readonly Mock<ILoginAttemptService> _loginAttempts = new();
    private readonly DateTime _now = new(2026, 3, 15, 12, 0, 0, DateTimeKind.Utc);

    public AuthServiceTests()
    {
        _clock.SetupGet(c => c.UtcNow).Returns(_now);
        _passwordHasher.Setup(h => h.Hash(It.IsAny<string>())).Returns("hashed");
        _passwordHasher.Setup(h => h.Verify("Password1!", "hashed")).Returns(true);
        _tokenService.Setup(t => t.CreateAccessToken(It.IsAny<User>())).Returns("access-token");
        _tokenService.Setup(t => t.CreateRefreshToken()).Returns("refresh-token");
        _tokenService.Setup(t => t.HashRefreshToken("refresh-token")).Returns("refresh-hash");
        _tokenService.Setup(t => t.HashRefreshToken("old-refresh")).Returns("old-hash");
        _loginAttempts.Setup(a => a.IsLockedOut(It.IsAny<string>())).Returns(false);
    }

    private AuthService CreateSut() =>
        new(
            _users.Object,
            _refreshTokens.Object,
            _passwordHasher.Object,
            _tokenService.Object,
            _clock.Object,
            _loginAttempts.Object);

    [Fact]
    public async Task RegisterAsync_Succeeds_WhenInputIsValid()
    {
        _users.Setup(r => r.GetByUsernameAsync("alice", It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);
        _users.Setup(r => r.GetByEmailAsync("alice@example.com", It.IsAny<CancellationToken>())).ReturnsAsync((User?)null);

        var result = await CreateSut().RegisterAsync(new RegisterRequest("alice", "alice@example.com", "Password1!"));

        result.AccessToken.Should().Be("access-token");
        result.RefreshToken.Should().Be("refresh-token");
        result.Username.Should().Be("alice");
        _users.Verify(r => r.CreateAsync(It.Is<User>(u => u.Username == "alice" && u.PasswordHash == "hashed"), It.IsAny<CancellationToken>()), Times.Once);
        _refreshTokens.Verify(r => r.CreateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_ThrowsConflict_WhenUsernameExists()
    {
        _users.Setup(r => r.GetByUsernameAsync("alice", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new User { Id = "1", Username = "alice", Email = "a@b.com", PasswordHash = "x", CreatedAt = _now });

        var act = async () => await CreateSut().RegisterAsync(new RegisterRequest("alice", "alice@example.com", "Password1!"));

        await act.Should().ThrowAsync<ConflictException>().WithMessage("*Username*");
    }

    [Fact]
    public async Task RegisterAsync_ThrowsValidation_WhenPasswordTooShort()
    {
        var act = async () => await CreateSut().RegisterAsync(new RegisterRequest("alice", "alice@example.com", "short"));

        await act.Should().ThrowAsync<ValidationException>().WithMessage("*Password*");
    }

    [Fact]
    public async Task LoginAsync_Succeeds_WithValidCredentials()
    {
        var user = new User { Id = "u1", Username = "alice", Email = "a@b.com", PasswordHash = "hashed", CreatedAt = _now };
        _users.Setup(r => r.GetByUsernameAsync("alice", It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await CreateSut().LoginAsync(new LoginRequest("alice", "Password1!"));

        result.UserId.Should().Be("u1");
        result.AccessToken.Should().Be("access-token");
        _loginAttempts.Verify(a => a.Reset("alice"), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ThrowsUnauthorized_WhenPasswordInvalid()
    {
        var user = new User { Id = "u1", Username = "alice", Email = "a@b.com", PasswordHash = "hashed", CreatedAt = _now };
        _users.Setup(r => r.GetByUsernameAsync("alice", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _passwordHasher.Setup(h => h.Verify("WrongPass1", "hashed")).Returns(false);

        var act = async () => await CreateSut().LoginAsync(new LoginRequest("alice", "WrongPass1"));

        await act.Should().ThrowAsync<UnauthorizedAppException>();
        _loginAttempts.Verify(a => a.RegisterFailedAttempt("alice"), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_ThrowsTooManyRequests_WhenLockedOut()
    {
        _loginAttempts.Setup(a => a.IsLockedOut("alice")).Returns(true);

        var act = async () => await CreateSut().LoginAsync(new LoginRequest("alice", "Password1!"));

        await act.Should().ThrowAsync<TooManyRequestsException>();
        _users.Verify(r => r.GetByUsernameAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshAsync_RotatesToken_WhenRefreshIsActive()
    {
        var existing = new RefreshToken
        {
            Id = "rt1",
            UserId = "u1",
            TokenHash = "old-hash",
            ExpiresAt = _now.AddDays(1),
            CreatedAt = _now.AddDays(-1)
        };
        var user = new User { Id = "u1", Username = "alice", Email = "a@b.com", PasswordHash = "hashed", CreatedAt = _now };
        _refreshTokens.Setup(r => r.GetByTokenHashAsync("old-hash", It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _users.Setup(r => r.GetByIdAsync("u1", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _refreshTokens
            .Setup(r => r.TryRevokeActiveAsync(existing, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var result = await CreateSut().RefreshAsync(new RefreshRequest("old-refresh"));

        result.RefreshToken.Should().Be("refresh-token");
        existing.RevokedAt.Should().Be(_now);
        existing.ReplacedByTokenId.Should().NotBeNullOrEmpty();
        _refreshTokens.Verify(r => r.TryRevokeActiveAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
        _refreshTokens.Verify(r => r.CreateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshAsync_ThrowsUnauthorized_WhenConcurrentRevokeLosesRace()
    {
        var existing = new RefreshToken
        {
            Id = "rt1",
            UserId = "u1",
            TokenHash = "old-hash",
            ExpiresAt = _now.AddDays(1),
            CreatedAt = _now.AddDays(-1)
        };
        var user = new User { Id = "u1", Username = "alice", Email = "a@b.com", PasswordHash = "hashed", CreatedAt = _now };
        _refreshTokens.Setup(r => r.GetByTokenHashAsync("old-hash", It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _users.Setup(r => r.GetByIdAsync("u1", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _refreshTokens
            .Setup(r => r.TryRevokeActiveAsync(existing, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = async () => await CreateSut().RefreshAsync(new RefreshRequest("old-refresh"));

        await act.Should().ThrowAsync<UnauthorizedAppException>();
        _refreshTokens.Verify(r => r.CreateAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RefreshAsync_ThrowsUnauthorized_WhenTokenExpired()
    {
        var existing = new RefreshToken
        {
            Id = "rt1",
            UserId = "u1",
            TokenHash = "old-hash",
            ExpiresAt = _now.AddMinutes(-1),
            CreatedAt = _now.AddDays(-1)
        };
        _refreshTokens.Setup(r => r.GetByTokenHashAsync("old-hash", It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        var act = async () => await CreateSut().RefreshAsync(new RefreshRequest("old-refresh"));

        await act.Should().ThrowAsync<UnauthorizedAppException>();
    }

    [Fact]
    public async Task LogoutAsync_RevokesActiveRefreshToken()
    {
        var existing = new RefreshToken
        {
            Id = "rt1",
            UserId = "u1",
            TokenHash = "old-hash",
            ExpiresAt = _now.AddDays(1),
            CreatedAt = _now
        };
        _refreshTokens.Setup(r => r.GetByTokenHashAsync("old-hash", It.IsAny<CancellationToken>())).ReturnsAsync(existing);
        _refreshTokens
            .Setup(r => r.TryRevokeActiveAsync(existing, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await CreateSut().LogoutAsync(new LogoutRequest("old-refresh"));

        existing.RevokedAt.Should().Be(_now);
        _refreshTokens.Verify(r => r.TryRevokeActiveAsync(existing, It.IsAny<CancellationToken>()), Times.Once);
    }
}
