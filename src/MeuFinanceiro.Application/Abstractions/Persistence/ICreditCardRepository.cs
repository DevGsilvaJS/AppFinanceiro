using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Abstractions.Persistence;

public interface ICreditCardRepository
{
    Task AddAsync(CreditCard card, CancellationToken cancellationToken);

    Task<CreditCard?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<CreditCard?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    Task DeleteAsync(CreditCard card, CancellationToken cancellationToken);

    Task<PagedResult<CreditCard>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
