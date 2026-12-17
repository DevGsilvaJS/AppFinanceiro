using MeuFinanceiro.Application.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MeuFinanceiro.Infrastructure.Persistence;

internal static class DbSave
{
    public static async Task SaveAsync(
        DbContext context,
        CancellationToken cancellationToken,
        string conflictMessage = "Já existe um registro com esses dados.")
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (HasSqlState(exception, PostgresErrorCodes.UniqueViolation))
        {
            throw new ConflictException(conflictMessage);
        }
        catch (DbUpdateException exception) when (HasSqlState(exception, PostgresErrorCodes.ForeignKeyViolation))
        {
            throw new NotFoundException("Um dos registros relacionados não foi encontrado.");
        }
    }

    private static bool HasSqlState(Exception exception, string sqlState)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is PostgresException postgres && postgres.SqlState == sqlState)
                return true;
        }

        return false;
    }
}
