namespace TaskManagement.Domain.Entities;

public sealed class User
{
    public required string Id { get; init; }
    public required string Username { get; set; }
    public required string PasswordHash { get; set; }
    public required string Email { get; set; }
    public required DateTime CreatedAt { get; init; }
}
