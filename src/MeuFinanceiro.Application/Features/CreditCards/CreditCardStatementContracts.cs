using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.CreditCards;

public sealed record GetCreditCardStatementQuery(int Year, int Month);

public sealed record CreditCardStatementPaymentResponse(
    Guid Id,
    decimal Amount,
    DateTime ReceivedAt,
    Guid AccountId,
    Guid IncomeTransactionId);

public sealed record CreditCardStatementReceivableResponse(
    Guid Id,
    ThirdPartyReceivableStatus Status,
    decimal AmountDue,
    decimal AmountReceived,
    decimal Remaining,
    IReadOnlyList<CreditCardStatementPaymentResponse> Payments);

public sealed record CreditCardStatementLineResponse(
    Guid TransactionId,
    string Description,
    decimal Amount,
    DateTime Date,
    int InstallmentNumber,
    int InstallmentCount,
    Guid? ThirdPartyId,
    string? ThirdPartyName,
    CreditCardStatementReceivableResponse? Receivable);

public sealed record CreditCardStatementResponse(
    Guid CreditCardId,
    string CreditCardName,
    int Year,
    int Month,
    int ClosingDay,
    int DueDay,
    DateTime DueDate,
    decimal PersonalTotal,
    decimal ThirdPartyTotal,
    decimal StatementTotal,
    decimal ThirdPartyPendingTotal,
    IReadOnlyList<CreditCardStatementLineResponse> PersonalLines,
    IReadOnlyList<CreditCardStatementLineResponse> ThirdPartyLines);