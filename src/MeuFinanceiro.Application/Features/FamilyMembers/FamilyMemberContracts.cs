using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.FamilyMembers;

public sealed record CreateFamilyMemberRequest(
    string Name,
    string Email,
    string Password,
    string PasswordConfirmation,
    Relationship Relationship);

public sealed record UpdateFamilyMemberRequest(
    string Name,
    string Email,
    Relationship Relationship,
    string? Password = null,
    string? PasswordConfirmation = null);

public sealed record ListFamilyMembersQuery(int Page = 1, int PageSize = 20);

public sealed record FamilyMemberResponse(
    Guid Id,
    Guid UserId,
    string Name,
    string Email,
    Relationship Relationship,
    DateTime CreatedAt,
    DateTime UpdatedAt);

internal static class FamilyMemberMappings
{
    public static FamilyMemberResponse ToResponse(FamilyMember member, User person) =>
        new(
            member.Id,
            member.UserId,
            person.Name,
            person.Email,
            member.Relationship,
            member.CreatedAt,
            member.UpdatedAt);
}
