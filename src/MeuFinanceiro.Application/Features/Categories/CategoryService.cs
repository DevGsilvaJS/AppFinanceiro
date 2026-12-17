using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.Categories;

public sealed class CategoryService(
    ICategoryRepository categories,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<CreateCategoryRequest> createValidator,
    IValidator<ListCategoriesQuery> listValidator)
{
    public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);

        var category = Category.Create(
            userId,
            request.Name,
            request.Type,
            request.Color,
            request.Icon);

        await categories.AddAsync(category, cancellationToken);
        return CategoryMappings.ToResponse(category);
    }

    public async Task<PagedResult<CategoryResponse>> ListAsync(
        ListCategoriesQuery query,
        CancellationToken cancellationToken)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);

        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        await EnsureDefaultsAsync(userId, cancellationToken);
        var page = await categories.ListByUserAsync(userId, query.Page, query.PageSize, cancellationToken);
        return new PagedResult<CategoryResponse>(
            page.Items.Select(CategoryMappings.ToResponse).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalCount);
    }

    private async Task EnsureDefaultsAsync(Guid userId, CancellationToken cancellationToken)
    {
        var existing = await categories.ListAllByUserAsync(userId, cancellationToken);
        var keys = existing
            .Select(category => (category.Type, category.Name.ToLowerInvariant()))
            .ToHashSet();

        var missing = DefaultCategories.CreateForUser(userId)
            .Where(category => !keys.Contains((category.Type, category.Name.ToLowerInvariant())))
            .ToList();

        if (missing.Count == 0)
            return;

        await categories.AddRangeAsync(missing, cancellationToken);
    }
}
