using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Domain.Entities;

public sealed class Account
{
    public const int NameMaxLength = 120;
    public const int AgencyMaxLength = 10;
    public const int AccountNumberMaxLength = 20;

    private Account()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Name { get; private set; } = null!;

    public AccountType Type { get; private set; }

    public string? Agency { get; private set; }

    public string? AccountNumber { get; private set; }

    public decimal InitialBalance { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public bool IsActive { get; private set; }

    public static Account Create(
        Guid userId,
        string name,
        AccountType type,
        decimal initialBalance,
        string? agency = null,
        string? accountNumber = null)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Usuário é obrigatório.");

        Enumeration.EnsureDefined(type, "Tipo da conta");
        var bank = BankDetails(type, agency, accountNumber);

        return new Account
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = TextRules.Required(name, "Nome", NameMaxLength),
            Type = type,
            Agency = bank.Agency,
            AccountNumber = bank.AccountNumber,
            InitialBalance = Money.Ensure(initialBalance, "Saldo inicial"),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };
    }

    private static (string? Agency, string? AccountNumber) BankDetails(
        AccountType type,
        string? agency,
        string? accountNumber)
    {
        if (type != AccountType.Checking)
        {
            if (!string.IsNullOrWhiteSpace(agency) || !string.IsNullOrWhiteSpace(accountNumber))
                throw new DomainException("Agência e conta só são permitidas em conta corrente.");

            return (null, null);
        }

        return (RequireBankField(agency, "Agência", AgencyMaxLength), RequireBankField(accountNumber, "Conta", AccountNumberMaxLength));
    }

    private static string RequireBankField(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{field} é obrigatória.");

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new DomainException($"{field} deve ter no máximo {maxLength} caracteres.");

        return normalized;
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void Update(string name, string? agency, string? accountNumber, decimal? initialBalance = null)
    {
        Name = TextRules.Required(name, "Nome", NameMaxLength);
        var bank = BankDetails(Type, agency, accountNumber);
        Agency = bank.Agency;
        AccountNumber = bank.AccountNumber;

        if (initialBalance is decimal balance)
            InitialBalance = Money.Ensure(balance, "Saldo inicial");
    }
}
