using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.UnitTests.Application;

public class DefaultCategoriesTests
{
    [Fact]
    public void CreateForUser_builds_the_standard_expense_and_income_lists()
    {
        var userId = Guid.NewGuid();
        var items = DefaultCategories.CreateForUser(userId);

        Assert.Equal(DefaultCategories.TotalCount, items.Count);
        Assert.Equal(21, items.Count(item => item.Type == EntryType.Expense));
        Assert.Equal(19, items.Count(item => item.Type == EntryType.Income));
        Assert.All(items, item => Assert.Equal(userId, item.UserId));
        Assert.Contains(items, item => item.Name == "Moradia" && item.Type == EntryType.Expense);
        Assert.Contains(items, item => item.Name == "Salário" && item.Type == EntryType.Income);
        Assert.Contains(items, item => item.Name == "Outras receitas" && item.Type == EntryType.Income);
    }
}