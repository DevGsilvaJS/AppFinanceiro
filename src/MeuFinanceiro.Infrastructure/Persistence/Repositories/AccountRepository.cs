using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence.Repositories;

internal sealed class AccountRepository(MeuFinanceiroDbContext context) : IAccountRepository
{
    public async Task AddAsync(Account account, CancellationToken cancellationToken)
    {
        context.Accounts.Add(account);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public Task<Account?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.Accounts
            .AsNoTracking()
            .FirstOrDefaultAsync(account => account.Id == id && account.UserId == userId, cancellationToken);

    public Task<Account?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.Accounts.FirstOrDefaultAsync(
            account => account.Id == id && account.UserId == userId,
            cancellationToken);

    public Task SaveAsync(CancellationToken cancellationToken) =>
        DbSave.SaveAsync(context, cancellationToken);

    public async Task DeleteAsync(Account account, CancellationToken cancellationToken)
    {
        context.Accounts.Remove(account);
        await DbSave.SaveAsync(context, cancellationToken);
    }

    public async Task<PagedResult<Account>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = context.Accounts.AsNoTracking().Where(account => account.UserId == userId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(account => account.Name)
            .ThenBy(account => account.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Account>(items, page, pageSize, total);
    }
}
