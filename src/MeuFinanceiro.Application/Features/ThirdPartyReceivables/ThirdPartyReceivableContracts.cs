using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.ThirdPartyReceivables;

public sealed record ReceiveThirdPartyReceivableRequest(
    decimal? Amount,
    Guid? AccountId,
    DateTime? ReceivedAt);

public sealed record ThirdPartyReceivablePaymentResponse(
    Guid Id,
    decimal Amount,
    DateTime ReceivedAt,
    Guid AccountId,
    Guid IncomeTransactionId);

public sealed record ThirdPartyReceivableResponse(
    Guid Id,
    Guid TransactionId,
    Guid ThirdPartyId,
    ThirdPartyReceivableStatus Status,
    decimal AmountDue,
    decimal AmountReceived,
    decimal Remaining,
    IReadOnlyList<ThirdPartyReceivablePaymentResponse> Payments);