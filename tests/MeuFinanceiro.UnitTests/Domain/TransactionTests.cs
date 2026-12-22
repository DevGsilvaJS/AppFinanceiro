using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.UnitTests.Domain;

public class TransactionTests
{
    [Fact]
    public void Create_sets_the_movement_for_the_account_owner()
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Carteira", AccountType.Wallet, 150.75m);
        var category = Category.Create(userId, "Salário", EntryType.Income, "#00FF00", "cash");
        var date = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

        var transaction = Transaction.Create(
            account,
            category,
            "  Pagamento  ",
            1500m,
            EntryType.Income,
            date,
            TransactionStatus.Completed,
            "  ok  ");

        Assert.Equal(userId, transaction.UserId);
        Assert.Equal(account.Id, transaction.AccountId);
        Assert.Equal(category.Id, transaction.CategoryId);
        Assert.Equal("Pagamento", transaction.Description);
        Assert.Equal(1500m, transaction.Amount);
        Assert.Equal(EntryType.Income, transaction.Type);
        Assert.Equal(date, transaction.Date);
        Assert.Equal(DateTimeKind.Utc, transaction.Date.Kind);
        Assert.Equal(TransactionStatus.Completed, transaction.Status);
        Assert.Equal("ok", transaction.Notes);
        Assert.Equal(transaction.CreatedAt, transaction.UpdatedAt);
        Assert.Equal(DateTimeKind.Utc, transaction.CreatedAt.Kind);
    }

    [Fact]
    public void Create_treats_blank_notes_as_null_and_unspecified_dates_as_utc()
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Carteira", AccountType.Wallet, 0m);
        var category = Category.Create(userId, "Mercado", EntryType.Expense, "#FF0000", "cart");
        var unspecified = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Unspecified);

        var transaction = Transaction.Create(
            account,
            category,
            "Compras",
            20m,
            EntryType.Expense,
            unspecified,
            TransactionStatus.Pending,
            "   ");

        Assert.Null(transaction.Notes);
        Assert.Equal(DateTimeKind.Utc, transaction.Date.Kind);
        Assert.Equal(unspecified, transaction.Date);
    }

    [Fact]
    public void Create_converts_local_dates_to_utc()
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Carteira", AccountType.Wallet, 0m);
        var category = Category.Create(userId, "Mercado", EntryType.Expense, "#FF0000", "cart");
        var local = new DateTime(2026, 12, 16, 10, 0, 0, DateTimeKind.Local);

        var transaction = Transaction.Create(
            account,
            category,
            "Compras",
            20m,
            EntryType.Expense,
            local,
            TransactionStatus.Pending,
            null);

        Assert.Equal(DateTimeKind.Utc, transaction.Date.Kind);
        Assert.Equal(local.ToUniversalTime(), transaction.Date);
    }

    [Fact]
    public void Create_rejects_non_positive_amount()
    {
        var exception = Assert.Throws<DomainException>(() => Create(amount: 0m));
        Assert.Equal("Valor deve ser maior que zero.", exception.Message);
    }

    [Fact]
    public void Create_rejects_amount_with_extra_decimal_places()
    {
        var exception = Assert.Throws<DomainException>(() => Create(amount: 1.234m));
        Assert.Equal("Valor deve ter no máximo 2 casas decimais.", exception.Message);
    }

    [Fact]
    public void Create_rejects_category_of_another_type()
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Carteira", AccountType.Wallet, 0m);
        var category = Category.Create(userId, "Salário", EntryType.Income, "#00FF00", "cash");

        var exception = Assert.Throws<DomainException>(() =>
            Transaction.Create(
                account,
                category,
                "Compra",
                10m,
                EntryType.Expense,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null));

        Assert.Equal("O tipo da categoria deve ser o mesmo tipo da movimentação.", exception.Message);
    }

    [Fact]
    public void Create_rejects_account_and_category_from_different_users()
    {
        var account = Account.Create(Guid.NewGuid(), "Carteira", AccountType.Wallet, 0m);
        var category = Category.Create(Guid.NewGuid(), "Salário", EntryType.Income, "#00FF00", "cash");

        var exception = Assert.Throws<DomainException>(() =>
            Transaction.Create(
                account,
                category,
                "Salário",
                10m,
                EntryType.Income,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null));

        Assert.Equal("Conta e categoria devem pertencer ao mesmo usuário.", exception.Message);
    }

    [Fact]
    public void Create_rejects_inactive_account()
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Carteira", AccountType.Wallet, 0m);
        account.Deactivate();
        var category = Category.Create(userId, "Mercado", EntryType.Expense, "#FF0000", "cart");

        var exception = Assert.Throws<DomainException>(() =>
            Transaction.Create(
                account,
                category,
                "Compra",
                10m,
                EntryType.Expense,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null));

        Assert.Equal("A conta informada está inativa.", exception.Message);
    }

    [Fact]
    public void Create_rejects_inactive_category()
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Carteira", AccountType.Wallet, 0m);
        var category = Category.Create(userId, "Mercado", EntryType.Expense, "#FF0000", "cart");
        category.Deactivate();

        var exception = Assert.Throws<DomainException>(() =>
            Transaction.Create(
                account,
                category,
                "Compra",
                10m,
                EntryType.Expense,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null));

        Assert.Equal("A categoria informada está inativa.", exception.Message);
    }

    [Fact]
    public void Create_records_the_person_who_launched_it()
    {
        var ownerId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var account = Account.Create(ownerId, "Carteira", AccountType.Wallet, 0m);
        var category = Category.Create(ownerId, "Mercado", EntryType.Expense, "#FF0000", "cart");

        var transaction = Transaction.Create(
            account,
            category,
            "Padaria",
            12m,
            EntryType.Expense,
            DateTime.UtcNow,
            TransactionStatus.Completed,
            null,
            authorId);

        Assert.Equal(ownerId, transaction.UserId);
        Assert.Equal(authorId, transaction.CreatedByUserId);
    }

    [Fact]
    public void Create_rejects_an_empty_author()
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Carteira", AccountType.Wallet, 0m);
        var category = Category.Create(userId, "Mercado", EntryType.Expense, "#FF0000", "cart");

        var exception = Assert.Throws<DomainException>(() =>
            Transaction.Create(
                account,
                category,
                "Padaria",
                12m,
                EntryType.Expense,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null,
                Guid.Empty));

        Assert.Equal("Quem lançou a movimentação é obrigatório.", exception.Message);
    }

    [Fact]
    public void CreateOnCreditCard_assigns_the_same_author_to_every_installment()
    {
        var ownerId = Guid.NewGuid();
        var authorId = Guid.NewGuid();
        var card = CreditCard.Create(ownerId, "Nubank", 1000m, 3, 10, CreditCard.DefaultColor);
        var category = Category.Create(ownerId, "Mercado", EntryType.Expense, "#146B52", "food");

        var installments = Transaction.CreateOnCreditCard(
            card,
            category,
            "Geladeira",
            100m,
            new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc),
            TransactionStatus.Completed,
            null,
            2,
            authorId);

        Assert.All(installments, item =>
        {
            Assert.Equal(ownerId, item.UserId);
            Assert.Equal(authorId, item.CreatedByUserId);
        });
    }

    private static Transaction Create(decimal amount)
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Carteira", AccountType.Wallet, 0m);
        var category = Category.Create(userId, "Mercado", EntryType.Expense, "#FF0000", "cart");
        return Transaction.Create(
            account,
            category,
            "Compra",
            amount,
            EntryType.Expense,
            DateTime.UtcNow,
            TransactionStatus.Completed,
            null);
    }
}
