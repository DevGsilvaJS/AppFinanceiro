using FluentValidation;
using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common;
using MeuFinanceiro.Application.Common.Exceptions;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.Application.Features.FamilyMembers;

public sealed class FamilyMemberService(
    IFamilyMemberRepository members,
    IUserRepository users,
    ITransactionRepository transactions,
    IPasswordHasher passwords,
    ICurrentUser currentUser,
    IValidator<CreateFamilyMemberRequest> createValidator,
    IValidator<UpdateFamilyMemberRequest> updateValidator,
    IValidator<ListFamilyMembersQuery> listValidator)
{
    public async Task<FamilyMemberResponse> CreateAsync(
        CreateFamilyMemberRequest request,
        CancellationToken cancellationToken)
    {
        await createValidator.ValidateAndThrowAsync(request, cancellationToken);
        var principalUserId = await RequirePrincipalAsync(cancellationToken);
        var person = User.CreateForAccount(
            principalUserId,
            request.Name,
            request.Email,
            passwords.Hash(request.Password));
        await EnsureUniqueNameAsync(principalUserId, person.Name, null, cancellationToken);
        await EnsureEmailAvailableAsync(person.Email, null, cancellationToken);

        var link = FamilyMember.Create(principalUserId, person.Id, request.Relationship);
        await members.AddLinkedAsync(person, link, cancellationToken);
        return FamilyMemberMappings.ToResponse(link, person);
    }

    public async Task<FamilyMemberResponse> UpdateAsync(
        Guid id,
        UpdateFamilyMemberRequest request,
        CancellationToken cancellationToken)
    {
        await updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var principalUserId = await RequirePrincipalAsync(cancellationToken);
        var link = await members.GetTrackedByIdAsync(id, principalUserId, cancellationToken)
            ?? throw new NotFoundException("Familiar não encontrado.");
        var person = await members.GetTrackedMemberUserAsync(link.MemberUserId, principalUserId, cancellationToken)
            ?? throw new NotFoundException("Familiar não encontrado.");

        person.UpdateProfile(request.Name, request.Email);
        link.ChangeRelationship(request.Relationship);
        if (!string.IsNullOrWhiteSpace(request.Password))
            person.ChangePasswordHash(passwords.Hash(request.Password));

        await EnsureUniqueNameAsync(principalUserId, person.Name, person.Id, cancellationToken);
        await EnsureEmailAvailableAsync(person.Email, person.Id, cancellationToken);
        await members.SaveAsync(cancellationToken);
        return FamilyMemberMappings.ToResponse(link, person);
    }

    public async Task<FamilyMemberResponse> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var principalUserId = await RequirePrincipalAsync(cancellationToken);
        var profile = await members.GetProfileAsync(id, principalUserId, cancellationToken)
            ?? throw new NotFoundException("Familiar não encontrado.");
        return FamilyMemberMappings.ToResponse(profile.Member, profile.Person);
    }

    public async Task<PagedResult<FamilyMemberResponse>> ListAsync(
        ListFamilyMembersQuery query,
        CancellationToken cancellationToken)
    {
        await listValidator.ValidateAndThrowAsync(query, cancellationToken);
        var principalUserId = await RequirePrincipalAsync(cancellationToken);
        var page = await members.ListByPrincipalAsync(principalUserId, query.Page, query.PageSize, cancellationToken);
        return new PagedResult<FamilyMemberResponse>(
            page.Items.Select(item => FamilyMemberMappings.ToResponse(item.Member, item.Person)).ToArray(),
            page.Page,
            page.PageSize,
            page.TotalCount);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var principalUserId = await RequirePrincipalAsync(cancellationToken);
        var link = await members.GetTrackedByIdAsync(id, principalUserId, cancellationToken)
            ?? throw new NotFoundException("Familiar não encontrado.");
        var person = await members.GetTrackedMemberUserAsync(link.MemberUserId, principalUserId, cancellationToken)
            ?? throw new NotFoundException("Familiar não encontrado.");
        if (await transactions.AnyByAuthorAsync(person.Id, principalUserId, cancellationToken))
            throw new ConflictException("Este familiar lançou movimentações e não pode ser excluído.");

        await members.DeleteLinkedAsync(link, person, cancellationToken);
    }

    private async Task<Guid> RequirePrincipalAsync(CancellationToken cancellationToken)
    {
        var userId = await TenantGuard.RequireAsync(currentUser, users, cancellationToken);
        var principal = await users.GetByIdAsync(userId, cancellationToken)
            ?? throw new UnauthorizedException("A sessão é inválida. Entre novamente.");
        if (principal.PrincipalUserId is not null)
            throw new ConflictException("Somente a conta principal pode cadastrar familiares.");

        return principal.Id;
    }

    private async Task EnsureUniqueNameAsync(
        Guid principalUserId,
        string name,
        Guid? excludedMemberUserId,
        CancellationToken cancellationToken)
    {
        if (await members.NameExistsAsync(principalUserId, name.ToLowerInvariant(), excludedMemberUserId, cancellationToken))
            throw new ConflictException("Já existe um familiar com esse nome.");
    }

    private async Task EnsureEmailAvailableAsync(
        string email,
        Guid? excludedUserId,
        CancellationToken cancellationToken)
    {
        var existing = await users.GetByEmailAsync(email, cancellationToken);
        if (existing is not null && existing.Id != excludedUserId)
            throw new ConflictException("Já existe uma conta com esse e-mail.");
    }
}
