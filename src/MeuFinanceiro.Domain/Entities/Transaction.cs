using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Domain.Entities;

public sealed class Transaction
{
    public const int DescriptionMaxLength = 200;
    public const int NotesMaxLength = 1000;
    public const int MaxInstallments = 24;

    private Transaction()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid? AccountId { get; private set; }

    public Guid? CreditCardId { get; private set; }

    public Guid CategoryId { get; private set; }

    public string Description { get; private set; } = null!;

    public decimal Amount { get; private set; }

    public EntryType Type { get; private set; }

    public DateTime Date { get; private set; }

    public TransactionStatus Status { get; private set; }

    public string? Notes { get; private set; }

    public int InstallmentNumber { get; private set; }

    public int InstallmentCount { get; private set; }

    public Guid? InstallmentGroupId { get; private set; }

    public Guid? ThirdPartyId { get; private set; }

    public Guid CreatedByUserId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public static Transaction Create(
        Account account,
        Category category,
        string description,
        decimal amount,
        EntryType type,
        DateTime date,
        TransactionStatus status,
        string? notes) =>
        Create(account, category, description, amount, type, date, status, notes, account.UserId);

    public static Transaction Create(
        Account account,
        Category category,
        string description,
        decimal amount,
        EntryType type,
        DateTime date,
        TransactionStatus status,
        string? notes,
        Guid createdByUserId)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(category);
        EnsureAuthor(createdByUserId);

        if (account.UserId != category.UserId)
            throw new DomainException("Conta e categoria devem pertencer ao mesmo usuário.");

        if (!account.IsActive)
            throw new DomainException("A conta informada está inativa.");

        if (!category.IsActive)
            throw new DomainException("A categoria informada está inativa.");

        Enumeration.EnsureDefined(type, "Tipo da movimentação");
        Enumeration.EnsureDefined(status, "Status da movimentação");

        if (category.Type != type)
            throw new DomainException("O tipo da categoria deve ser o mesmo tipo da movimentação.");

        var now = DateTime.UtcNow;

        return new Transaction
        {
            Id = Guid.NewGuid(),
            UserId = account.UserId,
            AccountId = account.Id,
            CategoryId = category.Id,
            Description = TextRules.Required(description, "Descrição", DescriptionMaxLength),
            Amount = Money.EnsurePositive(amount, "Valor"),
            Type = type,
            Date = UtcDateTime.Normalize(date),
            Status = status,
            Notes = TextRules.Optional(notes, "Observações", NotesMaxLength),
            InstallmentNumber = 1,
            InstallmentCount = 1,
            CreatedByUserId = createdByUserId,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public static IReadOnlyList<Transaction> CreateOnCreditCard(
        CreditCard card,
        Category category,
        string description,
        decimal totalAmount,
        DateTime firstDate,
        TransactionStatus status,
        string? notes,
        int installments,
        ThirdParty? thirdParty = null) =>
        CreateOnCreditCard(
            card,
            category,
            description,
            totalAmount,
            firstDate,
            status,
            notes,
            installments,
            card.UserId,
            thirdParty);

    public static IReadOnlyList<Transaction> CreateOnCreditCard(
        CreditCard card,
        Category category,
        string description,
        decimal totalAmount,
        DateTime firstDate,
        TransactionStatus status,
        string? notes,
        int installments,
        Guid createdByUserId,
        ThirdParty? thirdParty = null)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(category);
        EnsureAuthor(createdByUserId);

        if (card.UserId != category.UserId)
            throw new DomainException("Cartão e categoria devem pertencer ao mesmo usuário.");

        if (thirdParty is not null && thirdParty.UserId != card.UserId)
            throw new DomainException("O terceiro e o cartão devem pertencer ao mesmo usuário.");

        if (!card.IsActive)
            throw new DomainException("O cartão informado está inativo.");

        if (!category.IsActive)
            throw new DomainException("A categoria informada está inativa.");

        if (category.Type != EntryType.Expense)
            throw new DomainException("Despesa no cartão exige uma categoria de despesa.");

        Enumeration.EnsureDefined(status, "Status da movimentação");

        if (installments < 1 || installments > MaxInstallments)
            throw new DomainException($"O parcelamento deve ser de 1 a {MaxInstallments} vezes.");

        var amounts = InstallmentSplit.Split(Money.EnsurePositive(totalAmount, "Valor"), installments);
        var descriptionText = TextRules.Required(description, "Descrição", DescriptionMaxLength);
        var notesText = TextRules.Optional(notes, "Observações", NotesMaxLength);
        var start = UtcDateTime.Normalize(firstDate);
        var groupId = installments == 1 ? (Guid?)null : Guid.NewGuid();
        var now = DateTime.UtcNow;

        return amounts.Select((amount, index) => new Transaction
        {
            Id = Guid.NewGuid(),
            UserId = card.UserId,
            CreditCardId = card.Id,
            CategoryId = category.Id,
            Description = descriptionText,
            Amount = amount,
            Type = EntryType.Expense,
            Date = UtcDateTime.Normalize(start.AddMonths(index)),
            Status = status,
            Notes = notesText,
            InstallmentNumber = index + 1,
            InstallmentCount = installments,
            InstallmentGroupId = groupId,
            ThirdPartyId = thirdParty?.Id,
            CreatedByUserId = createdByUserId,
            CreatedAt = now,
            UpdatedAt = now
        }).ToArray();
    }

    public void Cancel()
    {
        if (Status == TransactionStatus.Cancelled)
            return;

        Status = TransactionStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;
    }

    private static void EnsureAuthor(Guid createdByUserId)
    {
        if (createdByUserId == Guid.Empty)
            throw new DomainException("Quem lançou a movimentação é obrigatório.");
    }
}
