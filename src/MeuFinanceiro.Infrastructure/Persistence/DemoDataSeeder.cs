using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Domain.Entities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace MeuFinanceiro.Infrastructure.Persistence;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(
        IServiceProvider services,
        ILogger logger,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var scope = services.CreateAsyncScope();
            var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var password = configuration["Database:DemoPassword"];
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("Database:DemoPassword ausente. O usuário de demonstração não recebeu senha.");
                return;
            }

            var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
            var passwords = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var hash = passwords.Hash(password);
            var existing = await users.GetByIdAsync(DemoUser.Id, cancellationToken);
            if (existing is null)
            {
                await users.AddAsync(User.Create(DemoUser.Id, DemoUser.Name, DemoUser.Email, hash), cancellationToken);
                logger.LogInformation("Usuário de desenvolvimento {UserId} criado.", DemoUser.Id);
                return;
            }

            if (!string.IsNullOrWhiteSpace(existing.PasswordHash) && passwords.Matches(existing.PasswordHash, password))
                return;

            existing.ChangePasswordHash(hash);
            await users.UpdateAsync(existing, cancellationToken);
            logger.LogInformation("Senha do usuário de desenvolvimento {UserId} atualizada.", DemoUser.Id);
        }
        catch (Exception exception) when (exception is NpgsqlException or TimeoutException or IOException)
        {
            logger.LogWarning(
                "Banco indisponível ({Reason}). O usuário de desenvolvimento não foi criado.",
                exception.GetType().Name);
        }
    }
}
