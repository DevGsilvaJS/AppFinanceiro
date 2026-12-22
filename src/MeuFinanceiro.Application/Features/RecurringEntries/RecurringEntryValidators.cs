using FluentValidation;
using MeuFinanceiro.Application.Common.Validation;
using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.RecurringEntries;

public sealed class UpdateRecurringEntryRequestValidator : AbstractValidator<UpdateRecurringEntryRequest>
{
    public UpdateRecurringEntryRequestValidator()
    {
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

        RuleFor(request => request.CategoryId)
            .NotEmpty()
            .WithMessage("Categoria é obrigatória.");

        RuleFor(request => request.PostingDay)
            .InclusiveBetween(PostingCalendar.MinDay, PostingCalendar.MaxDay)
            .WithMessage("O dia de lançamento deve estar entre 1 e 31.");

        RuleFor(request => request.Notes)
            .MaximumLength(Transaction.NotesMaxLength)
            .WithMessage($"Observações devem ter no máximo {Transaction.NotesMaxLength} caracteres.")
            .When(request => request.Notes is not null);
    }
}

public sealed class ListRecurringEntriesQueryValidator : AbstractValidator<ListRecurringEntriesQuery>
{
    public ListRecurringEntriesQueryValidator()
    {
        RuleFor(query => query.Page).ValidPage();
        RuleFor(query => query.PageSize).ValidPageSize();
    }
}

public sealed class ListRecurringOccurrencesQueryValidator : AbstractValidator<ListRecurringOccurrencesQuery>
{
    public ListRecurringOccurrencesQueryValidator()
    {
        RuleFor(query => query.Year)
            .InclusiveBetween(2000, 2100)
            .When(query => query.Year is not null)
            .WithMessage("Ano do lançamento fixo é inválido.");

        RuleFor(query => query.Month)
            .InclusiveBetween(1, 12)
            .When(query => query.Month is not null)
            .WithMessage("Mês do lançamento fixo é inválido.");
    }
}

public sealed class PostRecurringOccurrenceRequestValidator : AbstractValidator<PostRecurringOccurrenceRequest>
{
    public PostRecurringOccurrenceRequestValidator()
    {
        RuleFor(request => request.AccountId)
            .NotEmpty()
            .WithMessage("Conta corrente é obrigatória.");
    }
}
