using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence;

internal static class NpgsqlOptions
{
    public static void Configure(DbContextOptionsBuilder options, string connectionString)
    {
        options.UseNpgsql(connectionString, npgsql =>
            npgsql.MigrationsAssembly(typeof(MeuFinanceiroDbContext).Assembly.GetName().Name));
    }
}
