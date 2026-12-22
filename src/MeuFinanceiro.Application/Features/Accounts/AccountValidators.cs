using FluentValidation;
using MeuFinanceiro.Application.Common.Validation;
using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.Accounts;

public sealed class CreateAccountRequestValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório.")
            .MaximumLength(Account.NameMaxLength)
            .WithMessage($"Nome deve ter no máximo {Account.NameMaxLength} caracteres.");

        RuleFor(request => request.Type)
            .IsInEnum()
            .WithMessage("Tipo da conta é inválido.");

        RuleFor(request => request.InitialBalance)
            .PrecisionScale(Money.Precision, Money.Scale, ignoreTrailingZeros: true)
            .WithMessage("Saldo inicial deve ser um valor monetário com até 2 casas decimais.");

        When(request => request.Type == AccountType.Checking, () =>
        {
            RuleFor(request => request.Agency)
                .NotEmpty()
                .WithMessage("Agência é obrigatória.")
                .MaximumLength(Account.AgencyMaxLength)
                .WithMessage($"Agência deve ter no máximo {Account.AgencyMaxLength} caracteres.");

            RuleFor(request => request.AccountNumber)
                .NotEmpty()
                .WithMessage("Conta é obrigatória.")
                .MaximumLength(Account.AccountNumberMaxLength)
                .WithMessage($"Conta deve ter no máximo {Account.AccountNumberMaxLength} caracteres.");
        });

        When(request => request.Type != AccountType.Checking, () =>
        {
            RuleFor(request => request.Agency)
                .Must(value => string.IsNullOrWhiteSpace(value))
                .WithMessage("Agência e conta só são permitidas em conta corrente.");

            RuleFor(request => request.AccountNumber)
                .Must(value => string.IsNullOrWhiteSpace(value))
                .WithMessage("Agência e conta só são permitidas em conta corrente.");
        });
    }
}

public sealed class UpdateAccountRequestValidator : AbstractValidator<UpdateAccountRequest>
{
    public UpdateAccountRequestValidator()
    {
        RuleFor(request => request.Name)
            .NotEmpty()
            .WithMessage("Nome é obrigatório.")
            .MaximumLength(Account.NameMaxLength)
            .WithMessage($"Nome deve ter no máximo {Account.NameMaxLength} caracteres.");

        When(request => request.InitialBalance is not null, () =>
        {
            RuleFor(request => request.InitialBalance!.Value)
                .PrecisionScale(Money.Precision, Money.Scale, ignoreTrailingZeros: true)
                .WithMessage("Saldo inicial deve ser um valor monetário com até 2 casas decimais.");
        });

        RuleFor(request => request.Agency)
            .MaximumLength(Account.AgencyMaxLength)
            .When(request => !string.IsNullOrWhiteSpace(request.Agency))
            .WithMessage($"Agência deve ter no máximo {Account.AgencyMaxLength} caracteres.");

        RuleFor(request => request.AccountNumber)
            .MaximumLength(Account.AccountNumberMaxLength)
            .When(request => !string.IsNullOrWhiteSpace(request.AccountNumber))
            .WithMessage($"Conta deve ter no máximo {Account.AccountNumberMaxLength} caracteres.");
    }
}

public sealed class ListAccountsQueryValidator : AbstractValidator<ListAccountsQuery>
{
    public ListAccountsQueryValidator()
    {
        RuleFor(query => query.Page).ValidPage();
        RuleFor(query => query.PageSize).ValidPageSize();
    }
}
