using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace MeuFinanceiro.Infrastructure.Persistence.Repositories;

internal sealed class FamilyMemberRepository(MeuFinanceiroDbContext context) : IFamilyMemberRepository
{
    public async Task AddLinkedAsync(User memberUser, FamilyMember link, CancellationToken cancellationToken)
    {
        context.Users.Add(memberUser);
        context.FamilyMembers.Add(link);
        await DbSave.SaveAsync(context, cancellationToken, "Já existe uma conta com esse e-mail.");
    }

    public async Task<FamilyMemberProfile?> GetProfileAsync(
        Guid id,
        Guid principalUserId,
        CancellationToken cancellationToken)
    {
        var row = await (
                from member in context.FamilyMembers.AsNoTracking()
                join person in context.Users.AsNoTracking() on member.MemberUserId equals person.Id
                where member.UserId == principalUserId && member.Id == id
                select new { member, person })
            .FirstOrDefaultAsync(cancellationToken);
        return row is null ? null : new FamilyMemberProfile(row.member, row.person);
    }

    public Task<FamilyMember?> GetByIdAsync(Guid id, Guid principalUserId, CancellationToken cancellationToken) =>
        context.FamilyMembers
            .AsNoTracking()
            .FirstOrDefaultAsync(
                member => member.Id == id && member.UserId == principalUserId,
                cancellationToken);

    public Task<FamilyMember?> GetTrackedByIdAsync(Guid id, Guid principalUserId, CancellationToken cancellationToken) =>
        context.FamilyMembers.FirstOrDefaultAsync(
            member => member.Id == id && member.UserId == principalUserId,
            cancellationToken);

    public Task<User?> GetTrackedMemberUserAsync(
        Guid memberUserId,
        Guid principalUserId,
        CancellationToken cancellationToken) =>
        context.Users.FirstOrDefaultAsync(
            user => user.Id == memberUserId && user.PrincipalUserId == principalUserId,
            cancellationToken);

    public Task<bool> NameExistsAsync(
        Guid principalUserId,
        string nameKey,
        Guid? excludedMemberUserId,
        CancellationToken cancellationToken)
    {
        var query = from member in context.FamilyMembers.AsNoTracking()
                    join person in context.Users.AsNoTracking() on member.MemberUserId equals person.Id
                    where member.UserId == principalUserId && person.Name.ToLower() == nameKey
                    select person.Id;

        if (excludedMemberUserId is Guid id)
            query = query.Where(userId => userId != id);

        return query.AnyAsync(cancellationToken);
    }

    public async Task<PagedResult<FamilyMemberProfile>> ListByPrincipalAsync(
        Guid principalUserId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query = from member in context.FamilyMembers.AsNoTracking()
                    join person in context.Users.AsNoTracking() on member.MemberUserId equals person.Id
                    where member.UserId == principalUserId
                    orderby person.Name, member.Id
                    select new { member, person };
        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<FamilyMemberProfile>(
            rows.Select(row => new FamilyMemberProfile(row.member, row.person)).ToArray(),
            page,
            pageSize,
            total);
    }

    public Task SaveAsync(CancellationToken cancellationToken) =>
        DbSave.SaveAsync(context, cancellationToken, "Já existe uma conta com esse e-mail.");

    public async Task DeleteLinkedAsync(FamilyMember link, User memberUser, CancellationToken cancellationToken)
    {
        context.FamilyMembers.Remove(link);
        context.Users.Remove(memberUser);
        await DbSave.SaveAsync(context, cancellationToken);
    }

}
