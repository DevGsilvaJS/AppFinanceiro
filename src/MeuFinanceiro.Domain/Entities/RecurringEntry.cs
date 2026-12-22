using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Domain.Entities;

public sealed class RecurringEntry
{
    private RecurringEntry()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid? AccountId { get; private set; }

    public Guid CategoryId { get; private set; }

    public string Description { get; private set; } = null!;

    public decimal Amount { get; private set; }

    public EntryType Type { get; private set; }

    public int PostingDay { get; private set; }

    public DateTime StartsOn { get; private set; }

    public string? Notes { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public static RecurringEntry Create(
        Account? account,
        Category category,
        string description,
        decimal amount,
        EntryType type,
        int postingDay,
        DateTime startsOn,
        string? notes,
        Guid createdByUserId)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (createdByUserId == Guid.Empty)
            throw new DomainException("Quem lançou a movimentação é obrigatório.");

        Enumeration.EnsureDefined(type, "Tipo da movimentação");

        if (category.UserId == Guid.Empty)
            throw new DomainException("Usuário é obrigatório.");

        if (!category.IsActive)
            throw new DomainException("A categoria informada está inativa.");

        if (category.Type != type)
            throw new DomainException("O tipo da categoria deve ser o mesmo tipo da movimentação.");

        var accountId = ResolveAccount(account, category.UserId, type);
        var now = DateTime.UtcNow;

        return new RecurringEntry
        {
            Id = Guid.NewGuid(),
            UserId = category.UserId,
            AccountId = accountId,
            CategoryId = category.Id,
            Description = TextRules.Required(description, "Descrição", Transaction.DescriptionMaxLength),
            Amount = Money.EnsurePositive(amount, "Valor"),
            Type = type,
            PostingDay = PostingCalendar.EnsureDay(postingDay),
            StartsOn = UtcDateTime.Normalize(startsOn),
            Notes = TextRules.Optional(notes, "Observações", Transaction.NotesMaxLength),
            CreatedByUserId = createdByUserId,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public void Update(
        Account? account,
        Category category,
        string description,
        decimal amount,
        int postingDay,
        string? notes)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (category.UserId != UserId)
            throw new DomainException("A categoria deve pertencer ao mesmo usuário.");

        if (!category.IsActive)
            throw new DomainException("A categoria informada está inativa.");

        if (category.Type != Type)
            throw new DomainException("O tipo da categoria deve ser o mesmo tipo da movimentação.");

        AccountId = ResolveAccount(account, UserId, Type);
        CategoryId = category.Id;
        Description = TextRules.Required(description, "Descrição", Transaction.DescriptionMaxLength);
        Amount = Money.EnsurePositive(amount, "Valor");
        PostingDay = PostingCalendar.EnsureDay(postingDay);
        Notes = TextRules.Optional(notes, "Observações", Transaction.NotesMaxLength);
        UpdatedAt = DateTime.UtcNow;
    }

    public DateTime DueDate(int year, int month) => PostingCalendar.DueDate(year, month, PostingDay);

    private static Guid? ResolveAccount(Account? account, Guid userId, EntryType type)
    {
        if (account is null)
            throw new DomainException(type == EntryType.Income
                ? "Receita fixa exige uma conta corrente."
                : "Despesa fixa exige uma conta.");

        if (account.UserId != userId)
            throw new DomainException("Conta e categoria devem pertencer ao mesmo usuário.");

        if (!account.IsActive)
            throw new DomainException("A conta informada está inativa.");

        if (type == EntryType.Income && account.Type != AccountType.Checking)
            throw new DomainException("Receita fixa deve entrar em uma conta corrente.");

        return account.Id;
    }
}
