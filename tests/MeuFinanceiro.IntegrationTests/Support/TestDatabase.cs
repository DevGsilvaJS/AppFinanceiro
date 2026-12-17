using MeuFinanceiro.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace MeuFinanceiro.IntegrationTests.Support;

internal static class TestDatabase
{
    public const string Name = "meufinanceiro_tests";

    public static async Task<string> PrepareAsync()
    {
        var connectionString = CreateConnectionString();
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (!string.Equals(builder.Database, Name, StringComparison.Ordinal))
            throw new InvalidOperationException("A suíte de integração só pode usar o banco meufinanceiro_tests.");

        await EnsureDatabaseExistsAsync(connectionString);

        var options = new DbContextOptionsBuilder<MeuFinanceiroDbContext>();
        options.UseNpgsql(connectionString);
        await using var context = new MeuFinanceiroDbContext(options.Options);
        await context.Database.MigrateAsync();
        return connectionString;
    }

    private static string CreateConnectionString()
    {
        var configured = Environment.GetEnvironmentVariable("MEUFINANCEIRO_TEST_CONNECTION");
        if (!string.IsNullOrWhiteSpace(configured))
            return WithTestDatabase(configured);

        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(MeuFinanceiroDbContextFactory.UserSecretsId)
            .AddEnvironmentVariables()
            .Build();

        var password = configuration["Database:Password"]
            ?? Environment.GetEnvironmentVariable("MEUFINANCEIRO_TEST_PASSWORD");

        if (string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Configure MEUFINANCEIRO_TEST_CONNECTION, MEUFINANCEIRO_TEST_PASSWORD ou o user secret Database:Password para executar os testes de integração.");
        }

        var host = Environment.GetEnvironmentVariable("MEUFINANCEIRO_TEST_HOST") ?? "localhost";
        var port = Environment.GetEnvironmentVariable("MEUFINANCEIRO_TEST_PORT") ?? "5432";
        var username = Environment.GetEnvironmentVariable("MEUFINANCEIRO_TEST_USERNAME") ?? "postgres";

        return WithTestDatabase($"Host={host};Port={port};Username={username};Password={password};Database={Name}");
    }

    private static string WithTestDatabase(string connectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = Name
        };

        return builder.ConnectionString;
    }

    private static async Task EnsureDatabaseExistsAsync(string connectionString)
    {
        var admin = new NpgsqlConnectionStringBuilder(connectionString)
        {
            Database = "postgres"
        };

        await using var connection = new NpgsqlConnection(admin.ConnectionString);
        await connection.OpenAsync();

        await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
        exists.Parameters.AddWithValue("name", Name);
        if (await exists.ExecuteScalarAsync() is not null)
            return;

        try
        {
            await using var create = new NpgsqlCommand($"CREATE DATABASE \"{Name}\"", connection);
            await create.ExecuteNonQueryAsync();
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.DuplicateDatabase)
        {
        }
    }
}
