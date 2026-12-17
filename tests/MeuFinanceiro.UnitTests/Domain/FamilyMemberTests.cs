using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.UnitTests.Domain;

public class FamilyMemberTests
{
    [Fact]
    public void Create_links_the_family_user_to_the_principal_account()
    {
        var principalId = Guid.NewGuid();
        var person = User.CreateForAccount(principalId, "  Maria Silva  ", "Maria@Example.com", "hash");

        var member = FamilyMember.Create(principalId, person.Id, Relationship.Mother);

        Assert.Equal(principalId, person.PrincipalUserId);
        Assert.Equal("Maria Silva", person.Name);
        Assert.Equal("maria@example.com", person.Email);
        Assert.Equal(principalId, member.UserId);
        Assert.Equal(person.Id, member.MemberUserId);
        Assert.Equal(Relationship.Mother, member.Relationship);
    }

    [Fact]
    public void Create_rejects_using_the_principal_as_the_family_user()
    {
        var principalId = Guid.NewGuid();

        var exception = Assert.Throws<DomainException>(() =>
            FamilyMember.Create(principalId, principalId, Relationship.Mother));

        Assert.Equal("O familiar precisa ser outro usuário da conta principal.", exception.Message);
    }

    [Fact]
    public void ChangeRelationship_updates_only_the_link()
    {
        var principalId = Guid.NewGuid();
        var person = User.CreateForAccount(principalId, "Maria", "maria@example.com", "hash");
        var member = FamilyMember.Create(principalId, person.Id, Relationship.Mother);

        member.ChangeRelationship(Relationship.Spouse);
        person.UpdateProfile("Ana Silva", "ana@example.com");

        Assert.Equal(Relationship.Spouse, member.Relationship);
        Assert.Equal("Ana Silva", person.Name);
        Assert.Equal(principalId, person.PrincipalUserId);
    }
}
