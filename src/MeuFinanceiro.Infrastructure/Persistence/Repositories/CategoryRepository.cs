using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence.Repositories;

internal sealed class CategoryRepository(MeuFinanceiroDbContext context) : ICategoryRepository
{
    public async Task AddAsync(Category category, CancellationToken cancellationToken)
    {
        context.Categories.Add(category);
        await DbSave.SaveAsync(
            context,
            cancellationToken,
            "Já existe uma categoria com esse nome e esse tipo para o usuário.");
    }

    public async Task AddRangeAsync(IReadOnlyList<Category> categories, CancellationToken cancellationToken)
    {
        context.Categories.AddRange(categories);
        await DbSave.SaveAsync(
            context,
            cancellationToken,
            "Já existe uma categoria com esse nome e esse tipo para o usuário.");
    }

    public Task<Category?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(category => category.Id == id && category.UserId == userId, cancellationToken);

    public async Task<IReadOnlyList<Category>> ListAllByUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await context.Categories
            .AsNoTracking()
            .Where(category => category.UserId == userId)
            .ToListAsync(cancellationToken);

    public async Task<PagedResult<Category>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = context.Categories.AsNoTracking().Where(category => category.UserId == userId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(category => category.Name)
            .ThenBy(category => category.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Category>(items, page, pageSize, total);
    }
}
