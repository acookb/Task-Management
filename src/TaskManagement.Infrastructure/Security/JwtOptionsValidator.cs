using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace TaskManagement.Infrastructure.Security;

public sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public const string PlaceholderSigningKey = "CHANGE_ME_TO_A_LONG_RANDOM_SECRET_KEY_32+";
    private const int MinimumSigningKeyLength = 32;

    private readonly IHostEnvironment _environment;

    public JwtOptionsValidator(IHostEnvironment environment)
    {
        _environment = environment;
    }

    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.SigningKey))
        {
            return ValidateOptionsResult.Fail(
                "Jwt:SigningKey is required. Set it via environment variable Jwt__SigningKey, user-secrets, or appsettings.Development.json.");
        }

        if (options.SigningKey.Length < MinimumSigningKeyLength)
        {
            return ValidateOptionsResult.Fail(
                $"Jwt:SigningKey must be at least {MinimumSigningKeyLength} characters.");
        }

        if (!_environment.IsDevelopment()
            && string.Equals(options.SigningKey, PlaceholderSigningKey, StringComparison.Ordinal))
        {
            return ValidateOptionsResult.Fail(
                "Jwt:SigningKey must not use the placeholder default outside Development.");
        }

        return ValidateOptionsResult.Success;
    }
}
