using FluentValidation;

namespace MeuFinanceiro.Application.Features.CreditCards;

public sealed class GetCreditCardStatementQueryValidator : AbstractValidator<GetCreditCardStatementQuery>
{
    public GetCreditCardStatementQueryValidator()
    {
        RuleFor(query => query.Year).InclusiveBetween(2000, 2100);
        RuleFor(query => query.Month).InclusiveBetween(1, 12);
    }
}