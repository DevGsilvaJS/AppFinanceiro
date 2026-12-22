using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.Accounts;

public sealed record CreateAccountRequest(
    string Name,
    AccountType Type,
    decimal InitialBalance,
    string? Agency = null,
    string? AccountNumber = null);

public sealed record UpdateAccountRequest(
    string Name,
    bool IsActive,
    decimal? InitialBalance = null,
    string? Agency = null,
    string? AccountNumber = null);

public sealed record ListAccountsQuery(int Page = 1, int PageSize = 20);

public sealed record AccountResponse(
    Guid Id,
    Guid UserId,
    string Name,
    AccountType Type,
    decimal InitialBalance,
    DateTime CreatedAt,
    bool IsActive,
    string? Agency,
    string? AccountNumber);

internal static class AccountMappings
{
    public static AccountResponse ToResponse(Account account) =>
        new(
            account.Id,
            account.UserId,
            account.Name,
            account.Type,
            account.InitialBalance,
            account.CreatedAt,
            account.IsActive,
            account.Agency,
            account.AccountNumber);
}
