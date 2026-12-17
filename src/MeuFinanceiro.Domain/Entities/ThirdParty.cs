using MeuFinanceiro.Domain.Common;

namespace MeuFinanceiro.Domain.Entities;

public sealed class ThirdParty
{
    public const int NameMaxLength = 80;

    private ThirdParty()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Name { get; private set; } = null!;

    public string NameKey { get; private set; } = null!;

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public static ThirdParty Create(Guid userId, string name)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Usuário é obrigatório.");

        var now = DateTime.UtcNow;
        var party = new ThirdParty
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = now,
            UpdatedAt = now
        };
        party.ApplyName(name);
        return party;
    }

    public void Rename(string name)
    {
        ApplyName(name);
        UpdatedAt = DateTime.UtcNow;
    }

    private void ApplyName(string name)
    {
        Name = TextRules.Required(name, "Nome", NameMaxLength);
        NameKey = Name.ToLowerInvariant();
    }
}
