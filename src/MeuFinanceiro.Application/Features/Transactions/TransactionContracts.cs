using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.Transactions;

public sealed record CreateTransactionRequest(
    Guid? AccountId,
    Guid CategoryId,
    string Description,
    decimal Amount,
    EntryType Type,
    DateTime Date,
    TransactionStatus Status,
    string? Notes,
    Guid? CreditCardId = null,
    int Installments = 1,
    Guid? ThirdPartyId = null,
    bool IsFixed = false,
    int? PostingDay = null);

public sealed record ListTransactionsQuery(int Page = 1, int PageSize = 20);

public sealed record TransactionResponse(
    Guid Id,
    Guid UserId,
    Guid? AccountId,
    Guid CategoryId,
    string Description,
    decimal Amount,
    EntryType Type,
    DateTime Date,
    TransactionStatus Status,
    string? Notes,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    Guid? CreditCardId,
    int InstallmentNumber,
    int InstallmentCount,
    Guid? InstallmentGroupId,
    Guid? ThirdPartyId,
    Guid CreatedByUserId,
    string CreatedByName);

internal static class TransactionMappings
{
    public static TransactionResponse ToResponse(Transaction transaction, string createdByName) =>
        new(
            transaction.Id,
            transaction.UserId,
            transaction.AccountId,
            transaction.CategoryId,
            transaction.Description,
            transaction.Amount,
            transaction.Type,
            transaction.Date,
            transaction.Status,
            transaction.Notes,
            transaction.CreatedAt,
            transaction.UpdatedAt,
            transaction.CreditCardId,
            transaction.InstallmentNumber,
            transaction.InstallmentCount,
            transaction.InstallmentGroupId,
            transaction.ThirdPartyId,
            transaction.CreatedByUserId,
            createdByName);
}
