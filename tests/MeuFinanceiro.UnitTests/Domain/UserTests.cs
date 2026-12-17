using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;

namespace MeuFinanceiro.UnitTests.Domain;

public class UserTests
{
    [Fact]
    public void Create_normalizes_name_and_email()
    {
        var user = User.Create("  Ana Silva  ", " Ana@Mail.COM ", "hash");

        Assert.Equal("Ana Silva", user.Name);
        Assert.Equal("ana@mail.com", user.Email);
        Assert.NotEqual(Guid.Empty, user.Id);
        Assert.Equal(DateTimeKind.Utc, user.CreatedAt.Kind);
    }

    [Fact]
    public void Create_rejects_empty_name()
    {
        var exception = Assert.Throws<DomainException>(() => User.Create("   ", "ana@mail.com", "hash"));
        Assert.Equal("Nome é obrigatório.", exception.Message);
    }

    [Fact]
    public void Create_rejects_invalid_email()
    {
        var exception = Assert.Throws<DomainException>(() => User.Create("Ana", "ana-mail", "hash"));
        Assert.Equal("E-mail inválido.", exception.Message);
    }

    [Fact]
    public void Create_rejects_empty_id()
    {
        var exception = Assert.Throws<DomainException>(() => User.Create(Guid.Empty, "Ana", "ana@mail.com", "hash"));
        Assert.Equal("Identificador do usuário é obrigatório.", exception.Message);
    }
}
