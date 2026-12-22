using FluentValidation;
using MeuFinanceiro.Application.Common.Validation;
using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.CreditCards;

public sealed class CreateCreditCardRequestValidator : AbstractValidator<CreateCreditCardRequest>
{
    public CreateCreditCardRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório.")
            .MaximumLength(CreditCard.NameMaxLength)
            .WithMessage($"Nome deve ter no máximo {CreditCard.NameMaxLength} caracteres.");

        RuleFor(request => request.Color)
            .NotEmpty()
            .WithMessage("Cor é obrigatória.")
            .Matches("^#([0-9A-Fa-f]{6})$")
            .WithMessage("Cor deve estar no formato #RRGGBB.");

        RuleFor(request => request.Limit)
            .GreaterThan(0)
            .WithMessage("Limite deve ser maior que zero.")
            .PrecisionScale(Money.Precision, Money.Scale, ignoreTrailingZeros: true)
            .WithMessage("Limite deve ser um valor monetário com até 2 casas decimais.");

        RuleFor(request => request.ClosingDay)
            .InclusiveBetween(CreditCard.MinDay, CreditCard.MaxDay)
            .WithMessage($"Dia de fechamento deve estar entre {CreditCard.MinDay} e {CreditCard.MaxDay}.");

        RuleFor(request => request.DueDay)
            .InclusiveBetween(CreditCard.MinDay, CreditCard.MaxDay)
            .WithMessage($"Dia de vencimento deve estar entre {CreditCard.MinDay} e {CreditCard.MaxDay}.");
    }
}

public sealed class UpdateCreditCardRequestValidator : AbstractValidator<UpdateCreditCardRequest>
{
    public UpdateCreditCardRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório.")
            .MaximumLength(CreditCard.NameMaxLength)
            .WithMessage($"Nome deve ter no máximo {CreditCard.NameMaxLength} caracteres.");

        RuleFor(request => request.Color)
            .NotEmpty()
            .WithMessage("Cor é obrigatória.")
            .Matches("^#([0-9A-Fa-f]{6})$")
            .WithMessage("Cor deve estar no formato #RRGGBB.");

        RuleFor(request => request.Limit)
            .GreaterThan(0)
            .WithMessage("Limite deve ser maior que zero.")
            .PrecisionScale(Money.Precision, Money.Scale, ignoreTrailingZeros: true)
            .WithMessage("Limite deve ser um valor monetário com até 2 casas decimais.");

        RuleFor(request => request.ClosingDay)
            .InclusiveBetween(CreditCard.MinDay, CreditCard.MaxDay)
            .WithMessage($"Dia de fechamento deve estar entre {CreditCard.MinDay} e {CreditCard.MaxDay}.");

        RuleFor(request => request.DueDay)
            .InclusiveBetween(CreditCard.MinDay, CreditCard.MaxDay)
            .WithMessage($"Dia de vencimento deve estar entre {CreditCard.MinDay} e {CreditCard.MaxDay}.");
    }
}

public sealed class ListCreditCardsQueryValidator : AbstractValidator<ListCreditCardsQuery>
{
    public ListCreditCardsQueryValidator()
    {
        RuleFor(query => query.Page).ValidPage();
        RuleFor(query => query.PageSize).ValidPageSize();
    }
}
