using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace MeuFinanceiro.Infrastructure.Persistence;

public sealed class MeuFinanceiroDbContextFactory : IDesignTimeDbContextFactory<MeuFinanceiroDbContext>
{
    public const string UserSecretsId = "8f4c1a2e-7b6d-4e53-9a10-6c2d8f0e1b47";

    public MeuFinanceiroDbContext CreateDbContext(string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var configuration = new ConfigurationBuilder()
            .SetBasePath(FindApiProjectPath())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environment}.json", optional: true)
            .AddUserSecrets(UserSecretsId)
            .AddEnvironmentVariables()
            .Build();

        var options = new DbContextOptionsBuilder<MeuFinanceiroDbContext>();
        NpgsqlOptions.Configure(options, ConnectionStringFactory.Resolve(configuration));
        return new MeuFinanceiroDbContext(options.Options);
    }

    private static string FindApiProjectPath()
    {
        var current = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (current is not null)
        {
            foreach (var candidate in new[]
            {
                Path.Combine(current.FullName, "src", "MeuFinanceiro.API"),
                Path.Combine(current.FullName, "MeuFinanceiro.API")
            })
            {
                if (File.Exists(Path.Combine(candidate, "appsettings.json")))
                    return candidate;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException(
            "Não foi possível localizar o projeto MeuFinanceiro.API para ler a configuração do Entity Framework.");
    }
}
