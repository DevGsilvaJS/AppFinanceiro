using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Abstractions.Persistence;

public interface IThirdPartyReceivableRepository
{
    Task AddRangeAsync(IReadOnlyList<ThirdPartyReceivable> receivables, CancellationToken cancellationToken);

    Task<ThirdPartyReceivable?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ThirdPartyReceivable>> ListByTransactionIdsAsync(
        Guid userId,
        IReadOnlyList<Guid> transactionIds,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ThirdPartyReceivable>> ListOpenByThirdPartyAsync(
        Guid userId,
        Guid thirdPartyId,
        CancellationToken cancellationToken);

    Task EnsureForExpensesAsync(IReadOnlyList<Transaction> expenses, CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    Task ReceiveAsync(
        ThirdPartyReceivable receivable,
        ThirdPartyReceivablePayment payment,
        Transaction income,
        CancellationToken cancellationToken);

    Task ReactivateAsync(
        ThirdPartyReceivable receivable,
        IReadOnlyList<Transaction> incomesToCancel,
        CancellationToken cancellationToken);
}