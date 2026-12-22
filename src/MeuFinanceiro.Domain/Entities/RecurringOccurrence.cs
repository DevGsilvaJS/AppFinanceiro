using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Domain.Entities;

public sealed class RecurringOccurrence
{
    private RecurringOccurrence()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid RecurringEntryId { get; private set; }

    public int Year { get; private set; }

    public int Month { get; private set; }

    public DateTime DueDate { get; private set; }

    public RecurringOccurrenceStatus Status { get; private set; }

    public Guid? TransactionId { get; private set; }

    public Guid? AccountId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public static RecurringOccurrence Create(RecurringEntry entry, int year, int month)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (month is < 1 or > 12)
            throw new DomainException("Mês do lançamento fixo é inválido.");

        var now = DateTime.UtcNow;
        return new RecurringOccurrence
        {
            Id = Guid.NewGuid(),
            UserId = entry.UserId,
            RecurringEntryId = entry.Id,
            Year = year,
            Month = month,
            DueDate = entry.DueDate(year, month),
            Status = RecurringOccurrenceStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public static RecurringOccurrence CreatePosted(
        RecurringEntry entry,
        int year,
        int month,
        Guid transactionId,
        Guid accountId)
    {
        var occurrence = Create(entry, year, month);
        occurrence.MarkPosted(transactionId, accountId);
        return occurrence;
    }

    public void Reschedule(RecurringEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (entry.Id != RecurringEntryId)
            throw new DomainException("O lançamento fixo não corresponde a este mês.");

        if (Status == RecurringOccurrenceStatus.Posted)
            return;

        DueDate = entry.DueDate(Year, Month);
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkPosted(Guid transactionId, Guid accountId)
    {
        if (transactionId == Guid.Empty)
            throw new DomainException("A movimentação do lançamento fixo é obrigatória.");

        if (accountId == Guid.Empty)
            throw new DomainException("A conta do lançamento fixo é obrigatória.");

        if (Status == RecurringOccurrenceStatus.Posted)
            throw new DomainException("Este lançamento fixo já foi registrado neste mês.");

        Status = RecurringOccurrenceStatus.Posted;
        TransactionId = transactionId;
        AccountId = accountId;
        UpdatedAt = DateTime.UtcNow;
    }
}
