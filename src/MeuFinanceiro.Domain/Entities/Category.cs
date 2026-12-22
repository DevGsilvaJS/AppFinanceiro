using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Domain.Entities;

public sealed class Category
{
    public const int NameMaxLength = 80;
    public const int IconMaxLength = 50;

    private Category()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Name { get; private set; } = null!;

    public EntryType Type { get; private set; }

    public string Color { get; private set; } = null!;

    public string Icon { get; private set; } = null!;

    public bool IsActive { get; private set; }

    public static Category Create(Guid userId, string name, EntryType type, string color, string icon)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Usuário é obrigatório.");

        Enumeration.EnsureDefined(type, "Tipo da categoria");

        return new Category
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = TextRules.Required(name, "Nome", NameMaxLength),
            Type = type,
            Color = TextRules.Color(color),
            Icon = TextRules.Required(icon, "Ícone", IconMaxLength),
            IsActive = true
        };
    }

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    public void Update(string name, string color, string icon)
    {
        Name = TextRules.Required(name, "Nome", NameMaxLength);
        Color = TextRules.Color(color);
        Icon = TextRules.Required(icon, "Ícone", IconMaxLength);
    }
}
