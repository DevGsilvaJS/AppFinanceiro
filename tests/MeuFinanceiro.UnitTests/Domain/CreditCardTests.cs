using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.UnitTests.Domain;

public class CreditCardTests
{
    [Fact]
    public void Create_stores_the_card_for_the_owner()
    {
        var userId = Guid.NewGuid();

        var card = CreditCard.Create(userId, "  Nubank  ", 3500m, 3, 10, "#820AD1");

        Assert.Equal(userId, card.UserId);
        Assert.Equal("Nubank", card.Name);
        Assert.Equal(3500m, card.Limit);
        Assert.Equal(3, card.ClosingDay);
        Assert.Equal(10, card.DueDay);
        Assert.True(card.IsActive);
        Assert.Equal(DateTimeKind.Utc, card.CreatedAt.Kind);
    }

    [Fact]
    public void Create_rejects_a_day_outside_the_calendar_safe_range()
    {
        var exception = Assert.Throws<DomainException>(() =>
            CreditCard.Create(Guid.NewGuid(), "Nubank", 100m, 31, 10, CreditCard.DefaultColor));

        Assert.Equal("Dia de fechamento deve estar entre 1 e 28.", exception.Message);
    }

    [Fact]
    public void Split_puts_the_remainder_on_the_first_installment()
    {
        var parts = InstallmentSplit.Split(100m, 3);

        Assert.Equal([33.34m, 33.33m, 33.33m], parts);
        Assert.Equal(100m, parts.Sum());
    }

    [Fact]
    public void CreateOnCreditCard_builds_monthly_installments_without_an_account()
    {
        var userId = Guid.NewGuid();
        var card = CreditCard.Create(userId, "Nubank", 1000m, 3, 10, CreditCard.DefaultColor);
        var category = Category.Create(userId, "Mercado", EntryType.Expense, "#146B52", "food");
        var date = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

        var installments = Transaction.CreateOnCreditCard(
            card,
            category,
            "Geladeira",
            100m,
            date,
            TransactionStatus.Completed,
            null,
            3);

        Assert.Equal(3, installments.Count);
        Assert.All(installments, item =>
        {
            Assert.Null(item.AccountId);
            Assert.Equal(card.Id, item.CreditCardId);
            Assert.Equal(EntryType.Expense, item.Type);
            Assert.Equal(3, item.InstallmentCount);
            Assert.NotNull(item.InstallmentGroupId);
        });
        Assert.Equal(33.34m, installments[0].Amount);
        Assert.Equal(1, installments[0].InstallmentNumber);
        Assert.Equal(new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc), installments[0].Date);
        Assert.Equal(new DateTime(2027, 1, 17, 12, 0, 0, DateTimeKind.Utc), installments[1].Date);
        Assert.Equal(new DateTime(2027, 2, 17, 12, 0, 0, DateTimeKind.Utc), installments[2].Date);
        Assert.Equal(installments[0].InstallmentGroupId, installments[2].InstallmentGroupId);
    }

    [Fact]
    public void EnsureWithinLimit_rejects_a_purchase_above_the_available_limit()
    {
        var card = CreditCard.Create(Guid.NewGuid(), "Nubank", 100m, 1, 8, CreditCard.DefaultColor);

        var exception = Assert.Throws<DomainException>(() => card.EnsureWithinLimit(80m, 20.01m));

        Assert.Equal("O valor ultrapassa o limite disponível do cartão.", exception.Message);
    }

    [Fact]
    public void Update_due_day_applies_to_future_statement_months_only()
    {
        var card = CreditCard.Create(Guid.NewGuid(), "Nubank", 1000m, 3, 10, CreditCard.DefaultColor);
        var changedAt = new DateTime(2026, 12, 5, 0, 0, 0, DateTimeKind.Utc);

        card.Update("Nubank", CreditCard.DefaultColor, 1000m, 3, 15, changedAt);

        Assert.Equal(10, card.DueDayForStatement(2026, 12));
        Assert.Equal(15, card.DueDayForStatement(2027, 1));
    }
}
