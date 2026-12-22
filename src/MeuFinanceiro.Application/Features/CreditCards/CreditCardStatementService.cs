using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.CreditCards;

public sealed class CreditCardStatementService(
    ICreditCardRepository cards,
    ITransactionRepository transactions,
    IThirdPartyRepository parties,
    IThirdPartyReceivableRepository receivables,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<GetCreditCardStatementQuery> statementValidator)
{
    public async Task<CreditCardStatementResponse> GetAsync(
        Guid creditCardId,
        GetCreditCardStatementQuery query,
        CancellationToken cancellationToken)
    {
        await statementValidator.ValidateAndThrowAsync(query, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var card = await cards.GetByIdAsync(creditCardId, userId, cancellationToken)
            ?? throw new NotFoundException("Cartão não encontrado.");

        var monthTransactions = await transactions.ListByCreditCardMonthAsync(
            creditCardId,
            userId,
            query.Year,
            query.Month,
            cancellationToken);

        await receivables.EnsureForExpensesAsync(monthTransactions, cancellationToken);

        var thirdPartyIds = monthTransactions
            .Where(transaction => transaction.ThirdPartyId is not null)
            .Select(transaction => transaction.ThirdPartyId!.Value)
            .Distinct()
            .ToArray();

        var partyList = thirdPartyIds.Length == 0
            ? Array.Empty<Domain.Entities.ThirdParty>()
            : await parties.ListByIdsAsync(userId, thirdPartyIds, cancellationToken);
        var partyById = partyList.ToDictionary(party => party.Id);

        var receivableList = await receivables.ListByTransactionIdsAsync(
            userId,
            monthTransactions.Select(transaction => transaction.Id).ToArray(),
            cancellationToken);
        var receivableByTransaction = receivableList.ToDictionary(item => item.TransactionId);

        var personalLines = new List<CreditCardStatementLineResponse>();
        var thirdPartyLines = new List<CreditCardStatementLineResponse>();

        foreach (var transaction in monthTransactions)
        {
            receivableByTransaction.TryGetValue(transaction.Id, out var receivable);
            string? partyName = null;
            if (transaction.ThirdPartyId is Guid partyId && partyById.TryGetValue(partyId, out var party))
                partyName = party.Name;

            var line = new CreditCardStatementLineResponse(
                transaction.Id,
                transaction.Description,
                transaction.Amount,
                transaction.Date,
                transaction.InstallmentNumber,
                transaction.InstallmentCount,
                transaction.ThirdPartyId,
                partyName,
                receivable is null ? null : ToReceivableResponse(receivable));

            if (transaction.ThirdPartyId is null)
                personalLines.Add(line);
            else
                thirdPartyLines.Add(line);
        }

        var personalTotal = personalLines.Sum(line => line.Amount);
        var thirdPartyTotal = thirdPartyLines.Sum(line => line.Amount);
        var thirdPartyPending = thirdPartyLines.Sum(line => line.Receivable?.Remaining ?? line.Amount);

        var closingDay = card.ClosingDayForStatement(query.Year, query.Month);
        var dueDay = card.DueDayForStatement(query.Year, query.Month);
        var dueDate = StatementDueDate(query.Year, query.Month, dueDay);

        return new CreditCardStatementResponse(
            card.Id,
            card.Name,
            query.Year,
            query.Month,
            closingDay,
            dueDay,
            dueDate,
            personalTotal,
            thirdPartyTotal,
            personalTotal + thirdPartyTotal,
            thirdPartyPending,
            personalLines,
            thirdPartyLines);
    }

    private static CreditCardStatementReceivableResponse ToReceivableResponse(
        Domain.Entities.ThirdPartyReceivable receivable) =>
        new(
            receivable.Id,
            receivable.Status,
            receivable.AmountDue,
            receivable.AmountReceived,
            receivable.Remaining,
            receivable.Payments
                .OrderBy(payment => payment.ReceivedAt)
                .Select(payment => new CreditCardStatementPaymentResponse(
                    payment.Id,
                    payment.Amount,
                    payment.ReceivedAt,
                    payment.AccountId,
                    payment.IncomeTransactionId))
                .ToArray());

    private static DateTime StatementDueDate(int year, int month, int dueDay)
    {
        var next = new DateTime(year, month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);
        var clamped = Math.Min(dueDay, DateTime.DaysInMonth(next.Year, next.Month));
        return new DateTime(next.Year, next.Month, clamped, 12, 0, 0, DateTimeKind.Utc);
    }
}