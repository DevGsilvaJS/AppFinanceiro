using Microsoft.Extensions.Configuration;
using Npgsql;

namespace MeuFinanceiro.Infrastructure.Persistence;

public static class ConnectionStringFactory
{
    public const string Name = "DefaultConnection";

    public static string Resolve(IConfiguration configuration)
    {
        var connectionString = ResolveRaw(configuration);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                """
                A connection string do PostgreSQL não foi configurada.
                Defina ConnectionStrings:DefaultConnection, a variável ConnectionStrings__DefaultConnection
                ou DATABASE_URL (formato postgres:// ou postgresql://).
                """);
        }

        connectionString = connectionString.Trim();
        if (connectionString.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
            || connectionString.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            connectionString = FromDatabaseUrl(connectionString);
        }

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrEmpty(builder.Password))
        {
            var password = configuration["Database:Password"];
            if (!string.IsNullOrWhiteSpace(password))
                builder.Password = password;
        }

        if (string.IsNullOrEmpty(builder.Password))
        {
            throw new InvalidOperationException(
                "A senha do PostgreSQL não foi configurada. Use Database__Password ou inclua a senha na connection string.");
        }

        if (builder.SslMode == SslMode.Disable)
            builder.SslMode = SslMode.Prefer;

        return builder.ConnectionString;
    }

    private static string? ResolveRaw(IConfiguration configuration)
    {
        var fromConfig = configuration.GetConnectionString(Name);
        if (!string.IsNullOrWhiteSpace(fromConfig))
            return fromConfig;

        var databaseUrl = configuration["DATABASE_URL"];
        return string.IsNullOrWhiteSpace(databaseUrl) ? null : databaseUrl;
    }

    private static string FromDatabaseUrl(string databaseUrl)
    {
        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':', 2);

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty,
            SslMode = SslMode.Require
        };

        return builder.ConnectionString;
    }
}