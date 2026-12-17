using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.UnitTests.Domain;

public class AccountTests
{
    [Fact]
    public void Create_sets_active_account_in_utc()
    {
        var before = DateTime.UtcNow;
        var userId = Guid.NewGuid();

        var account = Account.Create(userId, "  Carteira  ", AccountType.Wallet, 0m);

        Assert.Equal("Carteira", account.Name);
        Assert.Equal(userId, account.UserId);
        Assert.Equal(AccountType.Wallet, account.Type);
        Assert.Equal(0m, account.InitialBalance);
        Assert.True(account.IsActive);
        Assert.Equal(DateTimeKind.Utc, account.CreatedAt.Kind);
        Assert.InRange(account.CreatedAt, before, DateTime.UtcNow);
    }

    [Fact]
    public void Create_allows_negative_initial_balance()
    {
        var account = Account.Create(Guid.NewGuid(), "Corrente", AccountType.Checking, -10.50m, " 1234 ", " 56789-0 ");
        Assert.Equal(-10.50m, account.InitialBalance);
        Assert.Equal("1234", account.Agency);
        Assert.Equal("56789-0", account.AccountNumber);
    }

    [Fact]
    public void Create_accepts_the_maximum_monetary_value()
    {
        var account = Account.Create(Guid.NewGuid(), "Poupança", AccountType.Savings, Money.MaxAbsoluteValue);
        Assert.Equal(Money.MaxAbsoluteValue, account.InitialBalance);
    }

    [Fact]
    public void Create_rejects_empty_name()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Account.Create(Guid.NewGuid(), " ", AccountType.Wallet, 0m));

        Assert.Equal("Nome é obrigatório.", exception.Message);
    }

    [Fact]
    public void Create_rejects_unknown_type()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Account.Create(Guid.NewGuid(), "Carteira", (AccountType)99, 0m));

        Assert.Equal("Tipo da conta é inválido.", exception.Message);
    }

    [Fact]
    public void Create_rejects_more_than_two_decimal_places()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Account.Create(Guid.NewGuid(), "Carteira", AccountType.Wallet, 10.555m));

        Assert.Equal("Saldo inicial deve ter no máximo 2 casas decimais.", exception.Message);
    }

    [Fact]
    public void Create_rejects_value_outside_the_monetary_range()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Account.Create(Guid.NewGuid(), "Carteira", AccountType.Wallet, Money.MaxAbsoluteValue + 0.01m));

        Assert.Equal("Saldo inicial está fora do intervalo permitido.", exception.Message);
    }

    [Fact]
    public void Create_rejects_empty_user()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Account.Create(Guid.Empty, "Carteira", AccountType.Wallet, 0m));

        Assert.Equal("Usuário é obrigatório.", exception.Message);
    }

    [Fact]
    public void Create_requires_agency_and_number_for_a_checking_account()
    {
        var missingAgency = Assert.Throws<DomainException>(() =>
            Account.Create(Guid.NewGuid(), "Corrente", AccountType.Checking, 0m, " ", "12345-6"));
        Assert.Equal("Agência é obrigatória.", missingAgency.Message);

        var missingNumber = Assert.Throws<DomainException>(() =>
            Account.Create(Guid.NewGuid(), "Corrente", AccountType.Checking, 0m, "1234", null));
        Assert.Equal("Conta é obrigatória.", missingNumber.Message);
    }

    [Fact]
    public void Create_rejects_bank_details_on_a_wallet()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Account.Create(Guid.NewGuid(), "Carteira", AccountType.Wallet, 0m, "1234", null));

        Assert.Equal("Agência e conta só são permitidas em conta corrente.", exception.Message);
    }

    [Fact]
    public void Deactivate_marks_the_account_inactive()
    {
        var account = Account.Create(Guid.NewGuid(), "Carteira", AccountType.Wallet, 0m);
        account.Deactivate();
        Assert.False(account.IsActive);
        account.Activate();
        Assert.True(account.IsActive);
    }
}
