using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.Transactions;

public sealed class TransactionService(
    ITransactionRepository transactions,
    IAccountRepository accounts,
    ICategoryRepository categories,
    ICreditCardRepository cards,
    IThirdPartyRepository parties,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<CreateTransactionRequest> createValidator,
    IValidator<ListTransactionsQuery> listValidator)
{
    public async Task<TransactionResponse> CreateAsync(
        CreateTransactionRequest request,
        CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var author = await RequireAuthorAsync(userId, cancellationToken);

        if (request.CreditCardId is Guid creditCardId && creditCardId != Guid.Empty)
            return await CreateOnCreditCardAsync(request, creditCardId, userId, author, cancellationToken);

        var account = await accounts.GetByIdAsync(request.AccountId!.Value, userId, cancellationToken)
            ?? throw new NotFoundException("Conta não encontrada.");

        var category = await categories.GetByIdAsync(request.CategoryId, userId, cancellationToken)
            ?? throw new NotFoundException("Categoria não encontrada.");

        var transaction = Transaction.Create(
            account,
            category,
            request.Description,
            request.Amount,
            request.Type,
            request.Date,
            request.Status,
            request.Notes,
            author.Id);

        await transactions.AddAsync(transaction, cancellationToken);
        return TransactionMappings.ToResponse(transaction, author.Name);
    }

    public async Task<PagedResult<TransactionResponse>> ListAsync(
        ListTransactionsQuery query,
        CancellationToken cancellationToken)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);

        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var page = await transactions.ListByUserAsync(userId, query.Page, query.PageSize, cancellationToken);
        var names = await users.ListNamesAsync(
            page.Items.Select(transaction => transaction.CreatedByUserId).Distinct().ToArray(),
            cancellationToken);
        return new PagedResult<TransactionResponse>(
            page.Items
                .Select(transaction => TransactionMappings.ToResponse(
                    transaction,
                    names.GetValueOrDefault(transaction.CreatedByUserId, string.Empty)))
                .ToArray(),
            page.Page,
            page.PageSize,
            page.TotalCount);
    }

    private async Task<User> RequireAuthorAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var person = await users.GetByIdAsync(currentUser.PersonId, cancellationToken)
            ?? throw new UnauthorizedException("A sessão é inválida. Entre novamente.");

        if (person.Id != tenantId && person.PrincipalUserId != tenantId)
            throw new UnauthorizedException("A sessão é inválida. Entre novamente.");

        return person;
    }

    private async Task<TransactionResponse> CreateOnCreditCardAsync(
        CreateTransactionRequest request,
        Guid creditCardId,
        Guid userId,
        User author,
        CancellationToken cancellationToken)
    {
        var card = await cards.GetByIdAsync(creditCardId, userId, cancellationToken)
            ?? throw new NotFoundException("Cartão não encontrado.");

        var category = await categories.GetByIdAsync(request.CategoryId, userId, cancellationToken)
            ?? throw new NotFoundException("Categoria não encontrada.");

        var committed = await transactions.SumCommittedByCardAsync(card.Id, userId, cancellationToken);
        card.EnsureWithinLimit(committed, request.Amount);

        ThirdParty? party = null;
        if (request.ThirdPartyId is Guid thirdPartyId && thirdPartyId != Guid.Empty)
        {
            party = await parties.GetByIdAsync(thirdPartyId, userId, cancellationToken)
                ?? throw new NotFoundException("Terceiro não encontrado.");
        }

        var installments = Transaction.CreateOnCreditCard(
            card,
            category,
            request.Description,
            request.Amount,
            request.Date,
            request.Status,
            request.Notes,
            request.Installments,
            author.Id,
            party);

        await transactions.AddRangeAsync(installments, cancellationToken);
        return TransactionMappings.ToResponse(installments[0], author.Name);
    }
}
