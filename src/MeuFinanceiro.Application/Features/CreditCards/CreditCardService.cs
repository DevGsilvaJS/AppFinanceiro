using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.CreditCards;

public sealed class CreditCardService(
    ICreditCardRepository cards,
    ITransactionRepository transactions,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<CreateCreditCardRequest> createValidator,
    IValidator<UpdateCreditCardRequest> updateValidator,
    IValidator<ListCreditCardsQuery> listValidator)
{
    public async Task<CreditCardResponse> CreateAsync(
        CreateCreditCardRequest request,
        CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);

        var card = CreditCard.Create(
            userId,
            request.Name,
            request.Limit,
            request.ClosingDay,
            request.DueDay,
            request.Color);
        await cards.AddAsync(card, cancellationToken);
        return CreditCardMappings.ToResponse(card);
    }

    public async Task<CreditCardResponse> UpdateAsync(
        Guid id,
        UpdateCreditCardRequest request,
        CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var card = await cards.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Cartão não encontrado.");

        card.Update(request.Name, request.Color, request.Limit, request.ClosingDay, request.DueDay, DateTime.UtcNow);
        await cards.SaveAsync(cancellationToken);
        return CreditCardMappings.ToResponse(card);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var card = await cards.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Cartão não encontrado.");

        if (await transactions.AnyByCreditCardAsync(card.Id, userId, cancellationToken))
            throw new ConflictException("Este cartão tem despesas vinculadas e não pode ser excluído.");

        await cards.DeleteAsync(card, cancellationToken);
    }

    public async Task<PagedResult<CreditCardResponse>> ListAsync(
        ListCreditCardsQuery query,
        CancellationToken cancellationToken)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var page = await cards.ListByUserAsync(userId, query.Page, query.PageSize, cancellationToken);
        return new PagedResult<CreditCardResponse>(
            page.Items.Select(CreditCardMappings.ToResponse).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalCount);
    }
}