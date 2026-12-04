using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TaskManagement.Application.Abstractions;
using TaskManagement.Infrastructure.Persistence;
using TaskManagement.Infrastructure.Repositories;
using TaskManagement.Infrastructure.Security;

namespace TaskManagement.Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? "Data Source=./data/taskmanagement.db";

        var schemaPath = ResolveSqlPath(configuration, "Sql:SchemaPath", "schema.sql");
        var seedPath = ResolveSqlPath(configuration, "Sql:SeedPath", "seed.sql");

        services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateOnStart();
        services.AddSingleton<ISqliteConnectionFactory>(_ => new SqliteConnectionFactory(connectionString));
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton(sp =>
        {
            var factory = sp.GetRequiredService<ISqliteConnectionFactory>();
            return new DatabaseInitializer(factory, schemaPath, seedPath);
        });

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddSingleton<ILoginAttemptService, InMemoryLoginAttemptService>();

        return services;
    }

    private static string ResolveSqlPath(IConfiguration configuration, string configKey, string fileName)
    {
        var configured = configuration[configKey];
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured))
        {
            return Path.GetFullPath(configured);
        }

        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "sql", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "sql", fileName),
            Path.Combine(AppContext.BaseDirectory, "sql", fileName),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "sql", fileName)
        };

        foreach (var candidate in candidates)
        {
            var full = Path.GetFullPath(candidate);
            if (File.Exists(full))
            {
                return full;
            }
        }

        throw new FileNotFoundException(
            $"Could not locate SQL script '{fileName}'. Set '{configKey}' or place files under ./sql.");
    }
}
