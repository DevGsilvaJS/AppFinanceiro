using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.ThirdParties;

public sealed record CreateThirdPartyRequest(string Name, Guid? DefaultReceivingAccountId = null);

public sealed record UpdateThirdPartyRequest(string Name, Guid? DefaultReceivingAccountId = null);

public sealed record ListThirdPartiesQuery(int Page = 1, int PageSize = 20);

public sealed record ThirdPartyResponse(
    Guid Id,
    Guid UserId,
    string Name,
    Guid? DefaultReceivingAccountId,
    DateTime CreatedAt,
    DateTime UpdatedAt);

internal static class ThirdPartyMappings
{
    public static ThirdPartyResponse ToResponse(ThirdParty party) =>
        new(party.Id, party.UserId, party.Name, party.DefaultReceivingAccountId, party.CreatedAt, party.UpdatedAt);
}
