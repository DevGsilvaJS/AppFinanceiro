using System.Net.Sockets;
using MeuFinanceiro.Application.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace MeuFinanceiro.Infrastructure.Persistence;

internal sealed class DatabaseHealthCheck(IConfiguration configuration) : IDatabaseHealthCheck
{
    public async Task<DatabaseHealth> CheckAsync(CancellationToken cancellationToken)
    {
        try
        {
            var connectionString = ConnectionStringFactory.Resolve(configuration);
            var options = new DbContextOptionsBuilder<MeuFinanceiroDbContext>();
            NpgsqlOptions.Configure(options, connectionString);

            await using var context = new MeuFinanceiroDbContext(options.Options);
            if (!await context.Database.CanConnectAsync(cancellationToken))
                return new DatabaseHealth(false, false);

            var pending = await context.Database.GetPendingMigrationsAsync(cancellationToken);
            return new DatabaseHealth(true, pending.Any());
        }
        catch (Exception exception) when (IsUnavailable(exception))
        {
            return new DatabaseHealth(false, false);
        }
    }

    private static bool IsUnavailable(Exception exception) =>
        exception is InvalidOperationException
            or NpgsqlException
            or TimeoutException
            or SocketException
            or IOException;
}
