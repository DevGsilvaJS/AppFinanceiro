using FluentValidation;

namespace MeuFinanceiro.Application.Features.ThirdPartyReceivables;

public sealed class ReceiveThirdPartyReceivableRequestValidator : AbstractValidator<ReceiveThirdPartyReceivableRequest>
{
    public ReceiveThirdPartyReceivableRequestValidator()
    {
        RuleFor(request => request.Amount)
            .GreaterThan(0)
            .When(request => request.Amount is not null)
            .WithMessage("Valor recebido deve ser maior que zero.");
    }
}