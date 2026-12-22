using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.Categories;

public sealed class CategoryService(
    ICategoryRepository categories,
    ITransactionRepository transactions,
    IRecurringEntryRepository recurringEntries,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<CreateCategoryRequest> createValidator,
    IValidator<UpdateCategoryRequest> updateValidator,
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

    public async Task<CategoryResponse> UpdateAsync(
        Guid id,
        UpdateCategoryRequest request,
        CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var category = await categories.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Categoria não encontrada.");

        category.Update(request.Name, request.Color, request.Icon);
        if (request.IsActive)
            category.Activate();
        else
            category.Deactivate();

        if (await categories.NameTypeExistsAsync(userId, category.Type, category.Name, category.Id, cancellationToken))
            throw new ConflictException("Já existe uma categoria com esse nome e esse tipo.");

        await categories.SaveAsync(cancellationToken);
        return CategoryMappings.ToResponse(category);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var category = await categories.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Categoria não encontrada.");

        if (await transactions.AnyByCategoryAsync(category.Id, userId, cancellationToken))
            throw new ConflictException("Esta categoria tem movimentações vinculadas e não pode ser excluída.");

        if (await recurringEntries.AnyByCategoryAsync(category.Id, userId, cancellationToken))
            throw new ConflictException("Esta categoria tem lançamentos fixos vinculados e não pode ser excluída.");

        await categories.DeleteAsync(category, cancellationToken);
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