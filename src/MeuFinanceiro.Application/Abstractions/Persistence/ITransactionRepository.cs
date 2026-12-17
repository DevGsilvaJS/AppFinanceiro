using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Abstractions.Persistence;

public interface ITransactionRepository
{
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken);

    Task AddRangeAsync(IReadOnlyList<Transaction> transactions, CancellationToken cancellationToken);

    Task<decimal> SumCommittedByCardAsync(Guid creditCardId, Guid userId, CancellationToken cancellationToken);

    Task<bool> AnyByThirdPartyAsync(Guid thirdPartyId, Guid userId, CancellationToken cancellationToken);

    Task<bool> AnyByAuthorAsync(Guid createdByUserId, Guid userId, CancellationToken cancellationToken);

    Task<PagedResult<Transaction>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
