using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence.Repositories;

internal sealed class ThirdPartyRepository(MeuFinanceiroDbContext context) : IThirdPartyRepository
{
    public async Task AddAsync(ThirdParty party, CancellationToken cancellationToken)
    {
        context.ThirdParties.Add(party);
        await DbSave.SaveAsync(context, cancellationToken, "Já existe um terceiro com esse nome.");
    }

    public Task<ThirdParty?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.ThirdParties
            .AsNoTracking()
            .FirstOrDefaultAsync(party => party.Id == id && party.UserId == userId, cancellationToken);

    public Task<ThirdParty?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.ThirdParties.FirstOrDefaultAsync(
            party => party.Id == id && party.UserId == userId,
            cancellationToken);

    public Task<bool> NameKeyExistsAsync(
        Guid userId,
        string nameKey,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var query = context.ThirdParties
            .AsNoTracking()
            .Where(party => party.UserId == userId && party.NameKey == nameKey);

        if (excludedId is Guid id)
            query = query.Where(party => party.Id != id);

        return query.AnyAsync(cancellationToken);
    }

    public async Task<PagedResult<ThirdParty>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = context.ThirdParties.AsNoTracking().Where(party => party.UserId == userId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(party => party.Name)
            .ThenBy(party => party.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ThirdParty>(items, page, pageSize, total);
    }

    public async Task<IReadOnlyList<ThirdParty>> ListByIdsAsync(
        Guid userId,
        IReadOnlyList<Guid> ids,
        CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
            return Array.Empty<ThirdParty>();

        return await context.ThirdParties
            .AsNoTracking()
            .Where(party => party.UserId == userId && ids.Contains(party.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<bool> AnyByDefaultAccountAsync(Guid accountId, Guid userId, CancellationToken cancellationToken) =>
        context.ThirdParties.AnyAsync(
            party => party.UserId == userId && party.DefaultReceivingAccountId == accountId,
            cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) =>
        DbSave.SaveAsync(context, cancellationToken, "Já existe um terceiro com esse nome.");

    public async Task DeleteAsync(ThirdParty party, CancellationToken cancellationToken)
    {
        context.ThirdParties.Remove(party);
        await DbSave.SaveAsync(context, cancellationToken);
    }
}
