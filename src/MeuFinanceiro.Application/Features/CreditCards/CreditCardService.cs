using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.CreditCards;

public sealed class CreditCardService(
    ICreditCardRepository cards,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<CreateCreditCardRequest> createValidator,
    IValidator<ListCreditCardsQuery> listValidator)
{
    public async Task<CreditCardResponse> CreateAsync(
        CreateCreditCardRequest request,
        CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);

        var card = CreditCard.Create(userId, request.Name, request.Limit, request.ClosingDay, request.DueDay);
        await cards.AddAsync(card, cancellationToken);
        return CreditCardMappings.ToResponse(card);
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
