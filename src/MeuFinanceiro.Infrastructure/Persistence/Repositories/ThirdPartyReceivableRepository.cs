using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence.Repositories;

internal sealed class ThirdPartyReceivableRepository(MeuFinanceiroDbContext context) : IThirdPartyReceivableRepository
{
    public async Task AddRangeAsync(IReadOnlyList<ThirdPartyReceivable> receivables, CancellationToken cancellationToken)
    {
        context.ThirdPartyReceivables.AddRange(receivables);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public Task<ThirdPartyReceivable?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.ThirdPartyReceivables
            .Include(receivable => receivable.Payments)
            .FirstOrDefaultAsync(receivable => receivable.Id == id && receivable.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<ThirdPartyReceivable>> ListByTransactionIdsAsync(
        Guid userId,
        IReadOnlyList<Guid> transactionIds,
        CancellationToken cancellationToken)
    {
        if (transactionIds.Count == 0)
            return Array.Empty<ThirdPartyReceivable>();

        return await context.ThirdPartyReceivables
            .AsNoTracking()
            .Include(receivable => receivable.Payments)
            .Where(receivable => receivable.UserId == userId && transactionIds.Contains(receivable.TransactionId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ThirdPartyReceivable>> ListOpenByThirdPartyAsync(
        Guid userId,
        Guid thirdPartyId,
        CancellationToken cancellationToken) =>
        await context.ThirdPartyReceivables
            .AsNoTracking()
            .Where(receivable =>
                receivable.UserId == userId
                && receivable.ThirdPartyId == thirdPartyId
                && receivable.Status != ThirdPartyReceivableStatus.Received)
            .ToListAsync(cancellationToken);

    public async Task EnsureForExpensesAsync(IReadOnlyList<Transaction> expenses, CancellationToken cancellationToken)
    {
        var candidates = expenses
            .Where(expense => expense.ThirdPartyId is not null && expense.CreditCardId is not null)
            .ToArray();

        if (candidates.Length == 0)
            return;

        var ids = candidates.Select(expense => expense.Id).ToArray();
        var existing = await context.ThirdPartyReceivables
            .AsNoTracking()
            .Where(receivable => ids.Contains(receivable.TransactionId))
            .Select(receivable => receivable.TransactionId)
            .ToListAsync(cancellationToken);

        var missing = candidates
            .Where(expense => !existing.Contains(expense.Id))
            .ToArray();

        if (missing.Length == 0)
            return;

        var partyIds = missing.Select(expense => expense.ThirdPartyId!.Value).Distinct().ToArray();
        var parties = await context.ThirdParties
            .AsNoTracking()
            .Where(party => partyIds.Contains(party.Id))
            .ToDictionaryAsync(party => party.Id, cancellationToken);

        var receivables = new List<ThirdPartyReceivable>(missing.Length);
        foreach (var expense in missing)
        {
            if (!parties.TryGetValue(expense.ThirdPartyId!.Value, out var party))
                continue;

            receivables.Add(ThirdPartyReceivable.Create(expense, party));
        }

        if (receivables.Count == 0)
            return;

        context.ThirdPartyReceivables.AddRange(receivables);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken) =>
        DbSave.SaveAsync(context, cancellationToken);

    public async Task ReceiveAsync(
        ThirdPartyReceivable receivable,
        ThirdPartyReceivablePayment payment,
        Transaction income,
        CancellationToken cancellationToken)
    {
        context.Transactions.Add(income);

        try
        {
            await DbSave.SaveAsync(context, cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("Não foi possível registrar o recebimento. Tente novamente.");
        }
    }

    public async Task ReactivateAsync(
        ThirdPartyReceivable receivable,
        IReadOnlyList<Transaction> incomesToCancel,
        CancellationToken cancellationToken)
    {
        context.ThirdPartyReceivablePayments.RemoveRange(receivable.Payments);
        foreach (var income in incomesToCancel)
            income.Cancel();

        try
        {
            await DbSave.SaveAsync(context, cancellationToken);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("Não foi possível reativar o recebimento. Tente novamente.");
        }
    }
}