using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence.Repositories;

internal sealed class TransactionRepository(MeuFinanceiroDbContext context) : ITransactionRepository
{
    public async Task AddAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        context.Transactions.Add(transaction);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public async Task AddRangeAsync(IReadOnlyList<Transaction> transactions, CancellationToken cancellationToken)
    {
        context.Transactions.AddRange(transactions);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public async Task<decimal> SumCommittedByCardAsync(
        Guid creditCardId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var sum = await context.Transactions
            .AsNoTracking()
            .Where(transaction =>
                transaction.CreditCardId == creditCardId
                && transaction.UserId == userId
                && transaction.Status != TransactionStatus.Cancelled)
            .SumAsync(transaction => (decimal?)transaction.Amount, cancellationToken);

        return sum ?? 0m;
    }

    public Task<bool> AnyByThirdPartyAsync(
        Guid thirdPartyId,
        Guid userId,
        CancellationToken cancellationToken) =>
        context.Transactions.AnyAsync(
            transaction => transaction.ThirdPartyId == thirdPartyId && transaction.UserId == userId,
            cancellationToken);

    public Task<bool> AnyByCategoryAsync(Guid categoryId, Guid userId, CancellationToken cancellationToken) =>
        context.Transactions.AnyAsync(
            transaction => transaction.CategoryId == categoryId && transaction.UserId == userId,
            cancellationToken);

    public Task<bool> AnyByAccountAsync(Guid accountId, Guid userId, CancellationToken cancellationToken) =>
        context.Transactions.AnyAsync(
            transaction => transaction.AccountId == accountId && transaction.UserId == userId,
            cancellationToken);

    public Task<bool> AnyByCreditCardAsync(Guid creditCardId, Guid userId, CancellationToken cancellationToken) =>
        context.Transactions.AnyAsync(
            transaction => transaction.CreditCardId == creditCardId && transaction.UserId == userId,
            cancellationToken);

    public Task<bool> AnyByAuthorAsync(
        Guid createdByUserId,
        Guid userId,
        CancellationToken cancellationToken) =>
        context.Transactions.AnyAsync(
            transaction => transaction.CreatedByUserId == createdByUserId && transaction.UserId == userId,
            cancellationToken);

    public async Task<PagedResult<Transaction>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = context.Transactions.AsNoTracking().Where(transaction => transaction.UserId == userId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderByDescending(transaction => transaction.Date)
            .ThenByDescending(transaction => transaction.CreatedAt)
            .ThenBy(transaction => transaction.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Transaction>(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<Transaction>> ListByCreditCardMonthAsync(
        Guid creditCardId,
        Guid userId,
        int year,
        int month,
        CancellationToken cancellationToken)
    {
        var start = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc);
        var end = start.AddMonths(1);

        return await context.Transactions
            .AsNoTracking()
            .Where(transaction =>
                transaction.CreditCardId == creditCardId
                && transaction.UserId == userId
                && transaction.Status != TransactionStatus.Cancelled
                && transaction.Date >= start
                && transaction.Date < end)
            .OrderBy(transaction => transaction.Date)
            .ThenBy(transaction => transaction.Description)
            .ThenBy(transaction => transaction.InstallmentNumber)
            .ToListAsync(cancellationToken);
    }

    public Task<Transaction?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.Transactions.FirstOrDefaultAsync(
            transaction => transaction.Id == id && transaction.UserId == userId,
            cancellationToken);
}
