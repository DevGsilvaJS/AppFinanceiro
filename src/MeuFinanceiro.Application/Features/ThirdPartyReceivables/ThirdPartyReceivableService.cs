using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.ThirdPartyReceivables;

public sealed class ThirdPartyReceivableService(
    IThirdPartyReceivableRepository receivables,
    ITransactionRepository transactions,
    IThirdPartyRepository parties,
    IAccountRepository accounts,
    ICategoryRepository categories,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<ReceiveThirdPartyReceivableRequest> receiveValidator)
{
    public const string ReimbursementCategoryName = "Reembolsos";

    public async Task<ThirdPartyReceivableResponse> ReceiveAsync(
        Guid receivableId,
        ReceiveThirdPartyReceivableRequest request,
        CancellationToken cancellationToken)
    {
        await receiveValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var author = await RequireAuthorAsync(userId, cancellationToken);

        var receivable = await receivables.GetTrackedByIdAsync(receivableId, userId, cancellationToken)
            ?? throw new NotFoundException("Parcela a receber não encontrada.");

        var expense = await transactions.GetTrackedByIdAsync(receivable.TransactionId, userId, cancellationToken)
            ?? throw new NotFoundException("Despesa vinculada não encontrada.");

        var party = await parties.GetByIdAsync(receivable.ThirdPartyId, userId, cancellationToken)
            ?? throw new NotFoundException("Terceiro não encontrado.");

        var amount = request.Amount ?? receivable.Remaining;
        var accountId = ResolveAccountId(request.AccountId, party);
        var account = await accounts.GetByIdAsync(accountId, userId, cancellationToken)
            ?? throw new NotFoundException("Conta não encontrada.");

        var category = await RequireReimbursementCategoryAsync(userId, cancellationToken);
        var receivedAt = request.ReceivedAt ?? DateTime.UtcNow;
        var installmentLabel = expense.InstallmentCount > 1
            ? $" (parcela {expense.InstallmentNumber}/{expense.InstallmentCount})"
            : string.Empty;
        var description = $"Reembolso · {party.Name} · {expense.Description}{installmentLabel}";

        var income = Transaction.Create(
            account,
            category,
            description,
            amount,
            EntryType.Income,
            receivedAt,
            TransactionStatus.Completed,
            null,
            author.Id);

        var payment = receivable.RegisterPayment(amount, receivedAt, account, income.Id);
        await receivables.ReceiveAsync(receivable, payment, income, cancellationToken);
        return ToResponse(receivable);
    }

    public async Task<ThirdPartyReceivableResponse> ReactivateAsync(Guid receivableId, CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var receivable = await receivables.GetTrackedByIdAsync(receivableId, userId, cancellationToken)
            ?? throw new NotFoundException("Parcela a receber não encontrada.");

        var incomes = new List<Transaction>();
        foreach (var payment in receivable.Payments.ToArray())
        {
            var income = await transactions.GetTrackedByIdAsync(payment.IncomeTransactionId, userId, cancellationToken);
            if (income is not null && income.Status != TransactionStatus.Cancelled)
                incomes.Add(income);
        }

        receivable.Reactivate();
        await receivables.ReactivateAsync(receivable, incomes, cancellationToken);
        return ToResponse(receivable);
    }

    private static Guid ResolveAccountId(Guid? requested, ThirdParty party)
    {
        if (requested is Guid id && id != Guid.Empty)
            return id;

        if (party.DefaultReceivingAccountId is Guid defaultAccount && defaultAccount != Guid.Empty)
            return defaultAccount;

        throw new DomainException("Selecione a conta corrente de recebimento ou cadastre uma conta padrão no terceiro.");
    }

    private async Task<Category> RequireReimbursementCategoryAsync(Guid userId, CancellationToken cancellationToken)
    {
        var items = await categories.ListAllByUserAsync(userId, cancellationToken);
        var category = items.FirstOrDefault(
            item => item.Type == EntryType.Income
                    && item.IsActive
                    && string.Equals(item.Name, ReimbursementCategoryName, StringComparison.OrdinalIgnoreCase));

        return category ?? throw new DomainException("Categoria de reembolsos não encontrada. Abra Categorias para o app sincronizar o padrão.");
    }

    private async Task<User> RequireAuthorAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var person = await users.GetByIdAsync(currentUser.PersonId, cancellationToken)
            ?? throw new UnauthorizedException("A sessão é inválida. Entre novamente.");

        if (person.Id != tenantId && person.PrincipalUserId != tenantId)
            throw new UnauthorizedException("A sessão é inválida. Entre novamente.");

        return person;
    }

    private static ThirdPartyReceivableResponse ToResponse(ThirdPartyReceivable receivable) =>
        new(
            receivable.Id,
            receivable.TransactionId,
            receivable.ThirdPartyId,
            receivable.Status,
            receivable.AmountDue,
            receivable.AmountReceived,
            receivable.Remaining,
            receivable.Payments
                .OrderBy(payment => payment.ReceivedAt)
                .Select(payment => new ThirdPartyReceivablePaymentResponse(
                    payment.Id,
                    payment.Amount,
                    payment.ReceivedAt,
                    payment.AccountId,
                    payment.IncomeTransactionId))
                .ToArray());
}