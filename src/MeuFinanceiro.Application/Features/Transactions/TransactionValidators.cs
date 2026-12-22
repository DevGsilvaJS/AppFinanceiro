using FluentValidation;
using MeuFinanceiro.Application.Common.Validation;
using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.Transactions;

public sealed class CreateTransactionRequestValidator : AbstractValidator<CreateTransactionRequest>
{
    public CreateTransactionRequestValidator()
    {
        RuleFor(request => request.AccountId)
            .NotEmpty()
            .When(request => request.CreditCardId is null || request.CreditCardId == Guid.Empty)
            .WithMessage("Conta é obrigatória.");

        RuleFor(request => request.AccountId)
            .Empty()
            .When(request => request.CreditCardId is Guid cardId && cardId != Guid.Empty)
            .WithMessage("Despesa no cartão não usa uma conta.");

        RuleFor(request => request.CreditCardId)
            .Empty()
            .When(request => request.AccountId is Guid accountId && accountId != Guid.Empty)
            .WithMessage("Escolha uma conta ou um cartão, não os dois.");

        RuleFor(request => request.Type)
            .Equal(EntryType.Expense)
            .When(request => request.CreditCardId is Guid cardId && cardId != Guid.Empty)
            .WithMessage("Só despesas podem ser lançadas no cartão.");

        RuleFor(request => request.Installments)
            .InclusiveBetween(1, Transaction.MaxInstallments)
            .WithMessage($"O parcelamento deve ser de 1 a {Transaction.MaxInstallments} vezes.");

        RuleFor(request => request.Installments)
            .Equal(1)
            .When(request => request.CreditCardId is null || request.CreditCardId == Guid.Empty)
            .WithMessage("Parcelamento só é permitido em despesas no cartão de crédito.");

        RuleFor(request => request.ThirdPartyId)
            .Empty()
            .When(request => request.CreditCardId is null || request.CreditCardId == Guid.Empty)
            .WithMessage("Despesa de terceiro só é permitida no cartão de crédito.");

        RuleFor(request => request.CategoryId)
            .NotEmpty()
            .WithMessage("Categoria é obrigatória.");

        RuleFor(request => request.Description)
            .NotEmpty()
            .WithMessage("Descrição é obrigatória.")
            .MaximumLength(Transaction.DescriptionMaxLength)
            .WithMessage($"Descrição deve ter no máximo {Transaction.DescriptionMaxLength} caracteres.");

        RuleFor(request => request.Amount)
            .GreaterThan(0)
            .WithMessage("Valor deve ser maior que zero.")
            .PrecisionScale(Money.Precision, Money.Scale, ignoreTrailingZeros: true)
            .WithMessage("Valor deve ser um valor monetário com até 2 casas decimais.");

        RuleFor(request => request.Type)
            .IsInEnum()
            .WithMessage("Tipo da movimentação é inválido.");

        RuleFor(request => request.Date)
            .Must(date => date != default)
            .WithMessage("Data é obrigatória.");

        RuleFor(request => request.Status)
            .IsInEnum()
            .WithMessage("Status da movimentação é inválido.");

        RuleFor(request => request.Notes)
            .MaximumLength(Transaction.NotesMaxLength)
            .WithMessage($"Observações devem ter no máximo {Transaction.NotesMaxLength} caracteres.")
            .When(request => request.Notes is not null);

        RuleFor(request => request.CreditCardId)
            .Empty()
            .When(request => request.IsFixed)
            .WithMessage("Lançamento fixo usa uma conta, não o cartão.");

        RuleFor(request => request.PostingDay)
            .InclusiveBetween(PostingCalendar.MinDay, PostingCalendar.MaxDay)
            .When(request => request.IsFixed && request.PostingDay is not null)
            .WithMessage("O dia de lançamento deve estar entre 1 e 31.");
    }
}

public sealed class ListTransactionsQueryValidator : AbstractValidator<ListTransactionsQuery>
{
    public ListTransactionsQueryValidator()
    {
        RuleFor(query => query.Page).ValidPage();
        RuleFor(query => query.PageSize).ValidPageSize();
    }
}
