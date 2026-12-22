using FluentValidation;
using MeuFinanceiro.Application.Common.Validation;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.Categories;

public sealed class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório.")
            .MaximumLength(Category.NameMaxLength)
            .WithMessage($"Nome deve ter no máximo {Category.NameMaxLength} caracteres.");

        RuleFor(request => request.Type)
            .IsInEnum()
            .WithMessage("Tipo da categoria é inválido.");

        RuleFor(request => request.Color)
            .NotEmpty()
            .WithMessage("Cor é obrigatória.")
            .Matches("^#([0-9A-Fa-f]{6})$")
            .WithMessage("Cor deve estar no formato #RRGGBB.");

        RuleFor(request => request.Icon)
            .NotEmpty()
            .WithMessage("Ícone é obrigatório.")
            .MaximumLength(Category.IconMaxLength)
            .WithMessage($"Ícone deve ter no máximo {Category.IconMaxLength} caracteres.");
    }
}

public sealed class UpdateCategoryRequestValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório.")
            .MaximumLength(Category.NameMaxLength)
            .WithMessage($"Nome deve ter no máximo {Category.NameMaxLength} caracteres.");

        RuleFor(request => request.Color)
            .NotEmpty()
            .WithMessage("Cor é obrigatória.")
            .Matches("^#([0-9A-Fa-f]{6})$")
            .WithMessage("Cor deve estar no formato #RRGGBB.");

        RuleFor(request => request.Icon)
            .NotEmpty()
            .WithMessage("Ícone é obrigatório.")
            .MaximumLength(Category.IconMaxLength)
            .WithMessage($"Ícone deve ter no máximo {Category.IconMaxLength} caracteres.");
    }
}

public sealed class ListCategoriesQueryValidator : AbstractValidator<ListCategoriesQuery>
{
    public ListCategoriesQueryValidator()
    {
        RuleFor(query => query.Page).ValidPage();
        RuleFor(query => query.PageSize).ValidPageSize();
    }
}
