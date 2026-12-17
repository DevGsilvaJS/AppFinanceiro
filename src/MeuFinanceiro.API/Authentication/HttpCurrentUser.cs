using System.Security.Claims;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Common.Exceptions;

namespace MeuFinanceiro.API.Authentication;

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid Id
    {
        get
        {
            var value = accessor.HttpContext?.User.FindFirstValue("tenant_id")
                ?? accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(value, out var userId) || userId == Guid.Empty)
                throw new UnauthorizedException("A sessão é inválida. Entre novamente.");

            return userId;
        }
    }

    public Guid PersonId
    {
        get
        {
            var value = accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(value, out var personId) || personId == Guid.Empty)
                throw new UnauthorizedException("A sessão é inválida. Entre novamente.");

            return personId;
        }
    }
}
