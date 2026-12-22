using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Abstractions.Persistence;

public interface ICategoryRepository
{
    Task AddAsync(Category category, CancellationToken cancellationToken);

    Task AddRangeAsync(IReadOnlyList<Category> categories, CancellationToken cancellationToken);

    Task<Category?> GetByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<Category?> GetTrackedByIdAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    Task<bool> NameTypeExistsAsync(
        Guid userId,
        EntryType type,
        string name,
        Guid? excludedId,
        CancellationToken cancellationToken);

    Task SaveAsync(CancellationToken cancellationToken);

    Task DeleteAsync(Category category, CancellationToken cancellationToken);

    Task<IReadOnlyList<Category>> ListAllByUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<PagedResult<Category>> ListByUserAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}
