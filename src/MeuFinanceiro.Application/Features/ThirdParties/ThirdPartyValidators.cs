using FluentValidation;
using MeuFinanceiro.Application.Common.Validation;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.ThirdParties;

public sealed class CreateThirdPartyRequestValidator : AbstractValidator<CreateThirdPartyRequest>
{
    public CreateThirdPartyRequestValidator()
    {
        RuleFor(request => request.Name).ValidThirdPartyName();
    }
}

public sealed class UpdateThirdPartyRequestValidator : AbstractValidator<UpdateThirdPartyRequest>
{
    public UpdateThirdPartyRequestValidator()
    {
        RuleFor(request => request.Name).ValidThirdPartyName();
    }
}

public sealed class ListThirdPartiesQueryValidator : AbstractValidator<ListThirdPartiesQuery>
{
    public ListThirdPartiesQueryValidator()
    {
        RuleFor(query => query.Page).ValidPage();
        RuleFor(query => query.PageSize).ValidPageSize();
    }
}

internal static class ThirdPartyNameRules
{
    public static IRuleBuilderOptions<T, string> ValidThirdPartyName<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty()
            .WithMessage("Nome é obrigatório.")
            .MaximumLength(ThirdParty.NameMaxLength)
            .WithMessage($"Nome deve ter no máximo {ThirdParty.NameMaxLength} caracteres.");
}
