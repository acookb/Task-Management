using TaskManagement.Domain.Entities;

namespace TaskManagement.Application.Abstractions;

public interface ITokenService
{
    string CreateAccessToken(User user);
    string CreateRefreshToken();
    string HashRefreshToken(string refreshToken);
}
