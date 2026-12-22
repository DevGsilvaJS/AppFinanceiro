using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence.Repositories;

internal sealed class CreditCardRepository(MeuFinanceiroDbContext context) : ICreditCardRepository
{
    public async Task AddAsync(CreditCard card, CancellationToken cancellationToken)
    {
        context.CreditCards.Add(card);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public Task<CreditCard?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.CreditCards
            .AsNoTracking()
            .FirstOrDefaultAsync(card => card.Id == id && card.UserId == userId, cancellationToken);

    public Task<CreditCard?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.CreditCards.FirstOrDefaultAsync(
            card => card.Id == id && card.UserId == userId,
            cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) =>
        DbSave.SaveAsync(context, cancellationToken);

    public async Task DeleteAsync(CreditCard card, CancellationToken cancellationToken)
    {
        context.CreditCards.Remove(card);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public async Task<PagedResult<CreditCard>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = context.CreditCards.AsNoTracking().Where(card => card.UserId == userId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(card => card.Name)
            .ThenBy(card => card.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<CreditCard>(items, page, pageSize, total);
    }
}
