using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.ThirdParties;

public sealed class ThirdPartyService(
    IThirdPartyRepository parties,
    ITransactionRepository transactions,
    IAccountRepository accounts,
    IUserRepository users,
    ICurrentUser currentUser,
    IValidator<CreateThirdPartyRequest> createValidator,
    IValidator<UpdateThirdPartyRequest> updateValidator,
    IValidator<ListThirdPartiesQuery> listValidator)
{
    public async Task<ThirdPartyResponse> CreateAsync(
        CreateThirdPartyRequest request,
        CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        await EnsureDefaultAccountAsync(userId, request.DefaultReceivingAccountId, cancellationToken);
        var party = ThirdParty.Create(userId, request.Name, request.DefaultReceivingAccountId);
        await EnsureUniqueNameAsync(userId, party.NameKey, null, cancellationToken);
        await parties.AddAsync(party, cancellationToken);
        return ThirdPartyMappings.ToResponse(party);
    }

    public async Task<ThirdPartyResponse> UpdateAsync(
        Guid id,
        UpdateThirdPartyRequest request,
        CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var party = await parties.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Terceiro não encontrado.");

        await EnsureDefaultAccountAsync(userId, request.DefaultReceivingAccountId, cancellationToken);
        party.UpdateProfile(request.Name, request.DefaultReceivingAccountId);
        await EnsureUniqueNameAsync(userId, party.NameKey, party.Id, cancellationToken);
        await parties.SaveAsync(cancellationToken);
        return ThirdPartyMappings.ToResponse(party);
    }

    public async Task<ThirdPartyResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var party = await parties.GetByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Terceiro não encontrado.");
        return ThirdPartyMappings.ToResponse(party);
    }

    public async Task<PagedResult<ThirdPartyResponse>> ListAsync(
        ListThirdPartiesQuery query,
        CancellationToken cancellationToken)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var page = await parties.ListByUserAsync(userId, query.Page, query.PageSize, cancellationToken);
        return new PagedResult<ThirdPartyResponse>(
            page.Items.Select(ThirdPartyMappings.ToResponse).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalCount);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var party = await parties.GetTrackedByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Terceiro não encontrado.");

        if (await transactions.AnyByThirdPartyAsync(party.Id, userId, cancellationToken))
            throw new ConflictException("Este terceiro tem despesas vinculadas e não pode ser excluído.");

        await parties.DeleteAsync(party, cancellationToken);
    }

    private async Task EnsureDefaultAccountAsync(
        Guid userId,
        Guid? accountId,
        CancellationToken cancellationToken)
    {
        if (accountId is not Guid id || id == Guid.Empty)
            return;

        var account = await accounts.GetByIdAsync(id, userId, cancellationToken)
            ?? throw new NotFoundException("Conta padrão de recebimento não encontrada.");

        if (account.Type != AccountType.Checking)
            throw new DomainException("A conta padrão de recebimento deve ser corrente.");

        if (!account.IsActive)
            throw new DomainException("A conta padrão informada está inativa.");
    }

    private async Task EnsureUniqueNameAsync(
        Guid userId,
        string nameKey,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        if (await parties.NameKeyExistsAsync(userId, nameKey, excludedId, cancellationToken))
            throw new ConflictException("Já existe um terceiro com esse nome.");
    }
}
