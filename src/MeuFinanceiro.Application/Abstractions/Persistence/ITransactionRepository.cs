using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Abstractions.Persistence;

public interface ITransactionRepository
{
    Task AddAsync(Transaction transaction, CancellationToken cancellationToken);

    Task AddRangeAsync(IReadOnlyList<Transaction> transactions, CancellationToken cancellationToken);

    Task<decimal> SumCommittedByCardAsync(Guid creditCardId, Guid userId, CancellationToken cancellationToken);

    Task<bool> AnyByThirdPartyAsync(Guid thirdPartyId, Guid userId, CancellationToken cancellationToken);

    Task<bool> AnyByCategoryAsync(Guid categoryId, Guid userId, CancellationToken cancellationToken);

    Task<bool> AnyByAccountAsync(Guid accountId, Guid userId, CancellationToken cancellationToken);

    Task<bool> AnyByCreditCardAsync(Guid creditCardId, Guid userId, CancellationToken cancellationToken);

    Task<bool> AnyByAuthorAsync(Guid createdByUserId, Guid userId, CancellationToken cancellationToken);

    Task<PagedResult<Transaction>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Transaction>> ListByCreditCardMonthAsync(
        Guid creditCardId,
        Guid userId,
        int year,
        int month,
        CancellationToken cancellationToken);

    Task<Transaction?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);
}
