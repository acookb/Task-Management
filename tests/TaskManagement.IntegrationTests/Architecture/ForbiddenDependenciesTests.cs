using FluentAssertions;

namespace TaskManagement.IntegrationTests.Architecture;

public class ForbiddenDependenciesTests
{
    [Fact]
    public void SolutionProjects_DoNotReference_ForbiddenPackages()
    {
        var root = FindRepoRoot();
        var projectFiles = Directory.GetFiles(root, "*.csproj", SearchOption.AllDirectories);
        var forbidden = new[]
        {
            "Microsoft.EntityFrameworkCore",
            "Dapper",
            "MediatR"
        };

        foreach (var project in projectFiles)
        {
            var content = File.ReadAllText(project);
            foreach (var package in forbidden)
            {
                content.Should().NotContain(package, because: $"{Path.GetFileName(project)} must not reference {package}");
            }
        }
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "sql", "schema.sql")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate repository root.");
    }
}
