using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;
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

    public Task<Category?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken) =>
        context.Categories.FirstOrDefaultAsync(
            category => category.Id == id && category.UserId == userId,
            cancellationToken);

    public Task<bool> NameTypeExistsAsync(
        Guid userId,
        EntryType type,
        string name,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var nameKey = name.Trim().ToLowerInvariant();
        return context.Categories.AnyAsync(
            category =>
                category.UserId == userId
                && category.Type == type
                && category.Name.ToLower() == nameKey
                && (excludedId == null || category.Id != excludedId),
            cancellationToken);
    }

    public Task SaveAsync(CancellationToken cancellationToken) =>
        DbSave.SaveAsync(
            context,
            cancellationToken,
            "Já existe uma categoria com esse nome e esse tipo para o usuário.");

    public async Task DeleteAsync(Category category, CancellationToken cancellationToken)
    {
        context.Categories.Remove(category);
        await DbSave.SaveAsync(context, cancellationToken);
    }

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
