using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.UnitTests.Domain;

public class RecurringEntryTests
{
    [Fact]
    public void Create_keeps_the_expense_account_and_posting_day()
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Carteira", AccountType.Wallet, 0m);
        var category = Category.Create(userId, "Moradia", EntryType.Expense, "#146B52", "home");
        var startsOn = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

        var entry = RecurringEntry.Create(
            account,
            category,
            "  Aluguel  ",
            1800m,
            EntryType.Expense,
            10,
            startsOn,
            "  mensal  ",
            userId);

        Assert.Equal(account.Id, entry.AccountId);
        Assert.Equal("Aluguel", entry.Description);
        Assert.Equal(10, entry.PostingDay);
        Assert.Equal("mensal", entry.Notes);
        Assert.Equal(new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc), entry.DueDate(2026, 12));
    }

    [Fact]
    public void Create_rejects_an_account_on_fixed_income()
    {
        var userId = Guid.NewGuid();
        var account = Account.Create(userId, "Corrente", AccountType.Checking, 0m, "1234", "56789-0");
        var category = Category.Create(userId, "Salário", EntryType.Income, "#146B52", "cash");

        var exception = Assert.Throws<DomainException>(() =>
            RecurringEntry.Create(
                account,
                category,
                "Salário",
                5000m,
                EntryType.Income,
                5,
                DateTime.UtcNow,
                null,
                userId));

        Assert.Equal("Receita fixa pede a conta corrente no lançamento de cada mês.", exception.Message);
    }

    [Fact]
    public void DueDate_uses_the_last_day_when_the_month_is_shorter()
    {
        Assert.Equal(
            new DateTime(2026, 2, 28, 12, 0, 0, DateTimeKind.Utc),
            PostingCalendar.DueDate(2026, 2, 31));
    }

    [Fact]
    public void Occurrence_marks_the_month_as_posted()
    {
        var userId = Guid.NewGuid();
        var category = Category.Create(userId, "Salário", EntryType.Income, "#146B52", "cash");
        var entry = RecurringEntry.Create(
            null,
            category,
            "Salário",
            5000m,
            EntryType.Income,
            5,
            new DateTime(2026, 12, 5, 12, 0, 0, DateTimeKind.Utc),
            null,
            userId);
        var occurrence = RecurringOccurrence.Create(entry, 2027, 1);
        var transactionId = Guid.NewGuid();
        var accountId = Guid.NewGuid();

        occurrence.MarkPosted(transactionId, accountId);

        Assert.Equal(RecurringOccurrenceStatus.Posted, occurrence.Status);
        Assert.Equal(transactionId, occurrence.TransactionId);
        Assert.Equal(accountId, occurrence.AccountId);
        Assert.Equal(new DateTime(2027, 1, 5, 12, 0, 0, DateTimeKind.Utc), occurrence.DueDate);
    }
}
