using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.UnitTests.Domain;

public class ThirdPartyTests
{
    [Fact]
    public void Create_trims_the_name_and_keeps_a_case_insensitive_key()
    {
        var userId = Guid.NewGuid();

        var party = ThirdParty.Create(userId, "  Mãe  ");

        Assert.Equal(userId, party.UserId);
        Assert.Equal("Mãe", party.Name);
        Assert.Equal("mãe", party.NameKey);
        Assert.Equal(DateTimeKind.Utc, party.CreatedAt.Kind);
    }

    [Fact]
    public void Rename_updates_the_name_without_changing_the_owner()
    {
        var party = ThirdParty.Create(Guid.NewGuid(), "Mãe");

        party.Rename("  Maria ");

        Assert.Equal("Maria", party.Name);
        Assert.Equal("maria", party.NameKey);
    }

    [Fact]
    public void CreateOnCreditCard_assigns_the_same_person_to_every_installment()
    {
        var userId = Guid.NewGuid();
        var card = CreditCard.Create(userId, "Nubank", 1000m, 3, 10, CreditCard.DefaultColor);
        var category = Category.Create(userId, "Mercado", EntryType.Expense, "#146B52", "food");
        var party = ThirdParty.Create(userId, "Mãe");

        var installments = Transaction.CreateOnCreditCard(
            card,
            category,
            "Farmácia",
            90m,
            new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc),
            TransactionStatus.Completed,
            null,
            3,
            party);

        Assert.All(installments, item => Assert.Equal(party.Id, item.ThirdPartyId));
        Assert.Equal(installments[0].ThirdPartyId, installments[2].ThirdPartyId);
    }

    [Fact]
    public void CreateOnCreditCard_rejects_a_person_from_another_user()
    {
        var ownerId = Guid.NewGuid();
        var card = CreditCard.Create(ownerId, "Nubank", 1000m, 3, 10, CreditCard.DefaultColor);
        var category = Category.Create(ownerId, "Mercado", EntryType.Expense, "#146B52", "food");
        var party = ThirdParty.Create(Guid.NewGuid(), "Mãe");

        var exception = Assert.Throws<DomainException>(() =>
            Transaction.CreateOnCreditCard(
                card,
                category,
                "Farmácia",
                10m,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null,
                1,
                party));

        Assert.Equal("O terceiro e o cartão devem pertencer ao mesmo usuário.", exception.Message);
    }
}
