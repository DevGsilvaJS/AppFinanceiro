using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.UnitTests.Domain;

public class CategoryTests
{
    [Fact]
    public void Create_normalizes_color_and_name()
    {
        var category = Category.Create(Guid.NewGuid(), "  Salário ", EntryType.Income, " #00aaff ", " cash ");

        Assert.Equal("Salário", category.Name);
        Assert.Equal("#00AAFF", category.Color);
        Assert.Equal("cash", category.Icon);
        Assert.Equal(EntryType.Income, category.Type);
        Assert.True(category.IsActive);
    }

    [Fact]
    public void Create_rejects_invalid_color()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Category.Create(Guid.NewGuid(), "Mercado", EntryType.Expense, "azul", "cart"));

        Assert.Equal("Cor deve estar no formato #RRGGBB.", exception.Message);
    }

    [Fact]
    public void Create_rejects_empty_icon()
    {
        var exception = Assert.Throws<DomainException>(() =>
            Category.Create(Guid.NewGuid(), "Mercado", EntryType.Expense, "#112233", " "));

        Assert.Equal("Ícone é obrigatório.", exception.Message);
    }
}
