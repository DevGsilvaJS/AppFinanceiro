using FluentValidation;

namespace MeuFinanceiro.Application.Common.Validation;

public static class PaginationRules
{
    public const int MaxPage = 100_000;
    public const int MaxPageSize = 100;

    public static IRuleBuilderOptions<T, int> ValidPage<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, MaxPage)
            .WithMessage($"A página deve estar entre 1 e {MaxPage}.");

    public static IRuleBuilderOptions<T, int> ValidPageSize<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(1, MaxPageSize)
            .WithMessage($"O tamanho da página deve estar entre 1 e {MaxPageSize}.");
}
