using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.Categories;

public sealed record CreateCategoryRequest(
    string Name,
    EntryType Type,
    string Color,
    string Icon);

public sealed record UpdateCategoryRequest(
    string Name,
    string Color,
    string Icon,
    bool IsActive);

public sealed record ListCategoriesQuery(int Page = 1, int PageSize = 20);

public sealed record CategoryResponse(
    Guid Id,
    Guid UserId,
    string Name,
    EntryType Type,
    string Color,
    string Icon,
    bool IsActive);

internal static class CategoryMappings
{
    public static CategoryResponse ToResponse(Category category) =>
        new(
            category.Id,
            category.UserId,
            category.Name,
            category.Type,
            category.Color,
            category.Icon,
            category.IsActive);
}
