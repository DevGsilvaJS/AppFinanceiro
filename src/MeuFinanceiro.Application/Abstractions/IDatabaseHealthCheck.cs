namespace MeuFinanceiro.Application.Abstractions;

public interface IDatabaseHealthCheck
{
    Task<DatabaseHealth> CheckAsync(CancellationToken cancellationToken);
}

public sealed record DatabaseHealth(bool IsConnected, bool HasPendingMigrations);
