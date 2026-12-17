using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.Accounts;

public sealed class AccountService(
    IAccountRepository accounts,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<CreateAccountRequest> createValidator,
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
}
