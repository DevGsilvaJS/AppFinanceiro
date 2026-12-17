using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Abstractions.Persistence;

public sealed record FamilyMemberProfile(FamilyMember Member, User Person);

public interface IFamilyMemberRepository
{
    Task AddLinkedAsync(User memberUser, FamilyMember link, CancellationToken cancellationToken);

    Task<FamilyMemberProfile?> GetProfileAsync(Guid id, Guid principalUserId, CancellationToken cancellationToken);

    Task<FamilyMember?> GetByIdAsync(Guid id, Guid principalUserId, CancellationToken cancellationToken);

    Task<FamilyMember?> GetTrackedByIdAsync(Guid id, Guid principalUserId, CancellationToken cancellationToken);

    Task<User?> GetTrackedMemberUserAsync(
        Guid memberUserId,
        Guid principalUserId,
        CancellationToken cancellationToken);

    Task<bool> NameExistsAsync(
        Guid principalUserId,
        string nameKey,
        Guid? excludedMemberUserId,
        CancellationToken cancellationToken);

    Task<PagedResult<FamilyMemberProfile>> ListByPrincipalAsync(
        Guid principalUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    Task DeleteLinkedAsync(FamilyMember link, User memberUser, CancellationToken cancellationToken);
}
