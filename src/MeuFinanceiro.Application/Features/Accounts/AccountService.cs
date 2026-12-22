using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.Accounts;

public sealed class AccountService(
    IAccountRepository accounts,
    ITransactionRepository transactions,
    IRecurringEntryRepository recurringEntries,
    IThirdPartyRepository parties,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<CreateAccountRequest> createValidator,
    IValidator<UpdateAccountRequest> updateValidator,
    IValidator<ListAccountsQuery> listValidator)
{
    public async Task<AccountResponse> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);

        var account = Account.Create(
            userId,
            request.Name,
            request.Type,
            request.InitialBalance,
            request.Agency,
            request.AccountNumber);
        await accounts.AddAsync(account, cancellationToken);
        return AccountMappings.ToResponse(account);
    }

    public async Task<AccountResponse> UpdateAsync(
        Guid id,
        UpdateAccountRequest request,
        CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var account = await accounts.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Conta não encontrada.");

        var hasUsage = await HasUsageAsync(account.Id, userId, cancellationToken);
        decimal? initialBalance = null;
        if (request.InitialBalance is decimal balance)
        {
            if (hasUsage)
                throw new ConflictException("Não é possível alterar o saldo inicial de uma conta com movimentações.");
            initialBalance = balance;
        }

        account.Update(request.Name, request.Agency, request.AccountNumber, initialBalance);
        if (request.IsActive)
            account.Activate();
        else
            account.Deactivate();

        await accounts.SaveAsync(cancellationToken);
        return AccountMappings.ToResponse(account);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var account = await accounts.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Conta não encontrada.");

        if (await HasUsageAsync(account.Id, userId, cancellationToken))
            throw new ConflictException("Esta conta tem dados vinculados e não pode ser excluída.");

        await accounts.DeleteAsync(account, cancellationToken);
    }

    public async Task<PagedResult<AccountResponse>> ListAsync(ListAccountsQuery query, CancellationToken cancellationToken)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);

        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var page = await accounts.ListByUserAsync(userId, query.Page, query.PageSize, cancellationToken);
        return new PagedResult<AccountResponse>(
            page.Items.Select(AccountMappings.ToResponse).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalCount);
    }

    private async Task<bool> HasUsageAsync(Guid accountId, Guid userId, CancellationToken cancellationToken) =>
        await transactions.AnyByAccountAsync(accountId, userId, cancellationToken)
        || await recurringEntries.AnyByAccountAsync(accountId, userId, cancellationToken)
        || await parties.AnyByDefaultAccountAsync(accountId, userId, cancellationToken);
}