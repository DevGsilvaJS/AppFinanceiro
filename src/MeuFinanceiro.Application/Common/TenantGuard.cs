using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Exceptions;

namespace MeuFinanceiro.Application.Common;

internal static class TenantGuard
{
    public static async Task<Guid> RequireAsync(
        ICurrentUser currentUser,
        IUserRepository users,
        CancellationToken cancellationToken)
    {
        var userId = currentUser.Id;
        if (!await users.ExistsAsync(userId, cancellationToken))
            throw new UnauthorizedException("A sessão é inválida. Entre novamente.");

        return userId;
    }
}
