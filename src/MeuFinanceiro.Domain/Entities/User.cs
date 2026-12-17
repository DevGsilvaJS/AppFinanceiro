using MeuFinanceiro.Domain.Common;

namespace MeuFinanceiro.Domain.Entities;

public sealed class User
{
    public const int NameMaxLength = 200;
    public const int EmailMaxLength = 320;
    public const int PasswordHashMaxLength = 500;

    private User()
    {
    }

    public Guid Id { get; private set; }

    public string Name { get; private set; } = null!;

    public string Email { get; private set; } = null!;

    public string PasswordHash { get; private set; } = null!;

    public Guid? PrincipalUserId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static User Create(string name, string email, string passwordHash) =>
        Create(Guid.NewGuid(), name, email, passwordHash, null);

    public static User Create(Guid id, string name, string email, string passwordHash) =>
        Create(id, name, email, passwordHash, null);

    public static User CreateForAccount(Guid principalUserId, string name, string email, string passwordHash)
    {
        if (principalUserId == Guid.Empty)
            throw new DomainException("Conta principal é obrigatória.");

        return Create(Guid.NewGuid(), name, email, passwordHash, principalUserId);
    }

    public void UpdateProfile(string name, string email)
    {
        Name = TextRules.Required(name, "Nome", NameMaxLength);
        Email = TextRules.Email(email, EmailMaxLength);
    }

    public void ChangePasswordHash(string passwordHash)
    {
        PasswordHash = RequiredHash(passwordHash);
    }

    private static User Create(Guid id, string name, string email, string passwordHash, Guid? principalUserId)
    {
        if (id == Guid.Empty)
            throw new DomainException("Identificador do usuário é obrigatório.");

        if (principalUserId == id)
            throw new DomainException("A conta principal precisa ser outro usuário.");

        return new User
        {
            Id = id,
            Name = TextRules.Required(name, "Nome", NameMaxLength),
            Email = TextRules.Email(email, EmailMaxLength),
            PasswordHash = RequiredHash(passwordHash),
            PrincipalUserId = principalUserId,
            CreatedAt = DateTime.UtcNow
        };
    }

    private static string RequiredHash(string? passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainException("Senha é obrigatória.");

        if (passwordHash.Length > PasswordHashMaxLength)
            throw new DomainException($"Senha deve ter no máximo {PasswordHashMaxLength} caracteres.");

        return passwordHash;
    }
}
