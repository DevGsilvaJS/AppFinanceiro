using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Application.Features.Categories;

public static class DefaultCategories
{
    private static readonly (string Color, string Icon)[] Styles =
    [
        ("#146B52", "home"),
        ("#1D4ED8", "food"),
        ("#7C3AED", "bus"),
        ("#C2410C", "health"),
        ("#B45309", "wallet"),
        ("#BE123C", "cart"),
        ("#0F6E56", "cash"),
        ("#334155", "card"),
    ];

    private static readonly string[] ExpenseNames =
    [
        "Moradia",
        "Alimentação",
        "Transporte",
        "Saúde",
        "Educação",
        "Compras pessoais",
        "Lazer e entretenimento",
        "Família e filhos",
        "Pets",
        "Vestuário e calçados",
        "Assinaturas e serviços",
        "Contas e serviços públicos",
        "Impostos e taxas",
        "Empréstimos e financiamentos",
        "Tarifas bancárias",
        "Seguros",
        "Viagens",
        "Beleza e cuidados pessoais",
        "Trabalho e negócios",
        "Doações e presentes",
        "Outros",
    ];

    private static readonly string[] IncomeNames =
    [
        "Salário",
        "Adiantamento salarial",
        "Freelance e serviços",
        "Comissão e bonificação",
        "Participação nos lucros",
        "Rendimentos de investimentos",
        "Dividendos",
        "Juros recebidos",
        "Aluguéis recebidos",
        "Venda de produtos",
        "Venda de bens",
        "Prestação de serviços",
        "Reembolsos",
        "Benefícios",
        "Aposentadoria e pensão",
        "Auxílios e benefícios governamentais",
        "Prêmios e sorteios",
        "Doações recebidas",
        "Outras receitas",
    ];

    public const int TotalCount = 40;

    public static IReadOnlyList<Category> CreateForUser(Guid userId)
    {
        var items = new List<Category>(TotalCount);
        var styleIndex = 0;

        foreach (var name in ExpenseNames)
        {
            items.Add(Create(userId, name, EntryType.Expense, ref styleIndex));
        }

        foreach (var name in IncomeNames)
        {
            items.Add(Create(userId, name, EntryType.Income, ref styleIndex));
        }

        return items;
    }

    private static Category Create(Guid userId, string name, EntryType type, ref int styleIndex)
    {
        var style = Styles[styleIndex % Styles.Length];
        styleIndex += 1;
        return Category.Create(userId, name, type, style.Color, style.Icon);
    }
}