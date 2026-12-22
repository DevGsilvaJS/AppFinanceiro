using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Abstractions.Persistence;

public interface IThirdPartyRepository
{
    Task AddAsync(ThirdParty party, CancellationToken cancellationToken);

    Task<ThirdParty?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<ThirdParty?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<bool> NameKeyExistsAsync(
        Guid userId,
        string nameKey,
        Guid? excludedId,
        CancellationToken cancellationToken);

    Task<PagedResult<ThirdParty>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ThirdParty>> ListByIdsAsync(
        Guid userId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken);

    Task<bool> AnyByDefaultAccountAsync(Guid accountId, Guid userId, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    Task DeleteAsync(ThirdParty party, CancellationToken cancellationToken);
}
