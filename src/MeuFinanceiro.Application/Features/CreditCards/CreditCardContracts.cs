using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.CreditCards;

public sealed record CreateCreditCardRequest(
    string Name,
    string Color,
    decimal Limit,
    int ClosingDay,
    int DueDay);

public sealed record UpdateCreditCardRequest(
    string Name,
    string Color,
    decimal Limit,
    int ClosingDay,
    int DueDay);

public sealed record ListCreditCardsQuery(int Page = 1, int PageSize = 20);

public sealed record CreditCardResponse(
    Guid Id,
    Guid UserId,
    string Name,
    string Color,
    decimal Limit,
    int ClosingDay,
    int DueDay,
    DateTime CreatedAt,
    bool IsActive);

internal static class CreditCardMappings
{
    public static CreditCardResponse ToResponse(CreditCard card) =>
        new(
            card.Id,
            card.UserId,
            card.Name,
            card.Color,
            card.Limit,
            card.ClosingDay,
            card.DueDay,
            card.CreatedAt,
            card.IsActive);
}
