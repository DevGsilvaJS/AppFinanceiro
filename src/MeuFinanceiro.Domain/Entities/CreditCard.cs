using MeuFinanceiro.Domain.Common;

namespace MeuFinanceiro.Domain.Entities;

public sealed class CreditCard
{
    public const int NameMaxLength = 80;
    public const int MinDay = 1;
    public const int MaxDay = 28;

    private CreditCard()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Name { get; private set; } = null!;

    public decimal Limit { get; private set; }

    public int ClosingDay { get; private set; }

    public int DueDay { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public bool IsActive { get; private set; }

    public static CreditCard Create(Guid userId, string name, decimal limit, int closingDay, int dueDay)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Usuário é obrigatório.");

        if (limit <= 0)
            throw new DomainException("Limite deve ser maior que zero.");

        return new CreditCard
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = TextRules.Required(name, "Nome", NameMaxLength),
            Limit = Money.EnsurePositive(limit, "Limite"),
            ClosingDay = Day(closingDay, "Dia de fechamento"),
            DueDay = Day(dueDay, "Dia de vencimento"),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };
    }

    public void EnsureWithinLimit(decimal committed, decimal purchase)
    {
        if (committed < 0 || purchase <= 0)
            throw new DomainException("Não foi possível calcular o limite do cartão.");

        if (committed + purchase > Limit)
            throw new DomainException("O valor ultrapassa o limite disponível do cartão.");
    }

    private static int Day(int day, string field)
    {
        if (day < MinDay || day > MaxDay)
            throw new DomainException($"{field} deve estar entre {MinDay} e {MaxDay}.");

        return day;
    }
}
