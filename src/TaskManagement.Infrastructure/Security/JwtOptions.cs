namespace TaskManagement.Infrastructure.Security;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "TaskManagement";
    public string Audience { get; set; } = "TaskManagement";
    public string SigningKey { get; set; } = JwtOptionsValidator.PlaceholderSigningKey;
    public int AccessTokenMinutes { get; set; } = 15;
}
