using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Domain.Entities;

public sealed class FamilyMember
{
    private FamilyMember()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid MemberUserId { get; private set; }

    public Relationship Relationship { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public static FamilyMember Create(Guid principalUserId, Guid memberUserId, Relationship relationship)
    {
        if (principalUserId == Guid.Empty || memberUserId == Guid.Empty)
            throw new DomainException("Usuário é obrigatório.");

        if (principalUserId == memberUserId)
            throw new DomainException("O familiar precisa ser outro usuário da conta principal.");

        Enumeration.EnsureDefined(relationship, "Parentesco");
        var now = DateTime.UtcNow;
        return new FamilyMember
        {
            Id = Guid.NewGuid(),
            UserId = principalUserId,
            MemberUserId = memberUserId,
            Relationship = relationship,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void ChangeRelationship(Relationship relationship)
    {
        Enumeration.EnsureDefined(relationship, "Parentesco");
        Relationship = relationship;
        UpdatedAt = DateTime.UtcNow;
    }
}
