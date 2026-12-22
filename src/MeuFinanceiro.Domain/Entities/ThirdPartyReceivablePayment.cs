using MeuFinanceiro.Domain.Common;

namespace MeuFinanceiro.Domain.Entities;

public sealed class ThirdPartyReceivablePayment
{
    private ThirdPartyReceivablePayment()
    {
    }

    public Guid Id { get; private set; }

    public Guid ReceivableId { get; private set; }

    public Guid UserId { get; private set; }

    public decimal Amount { get; private set; }

    public DateTime ReceivedAt { get; private set; }

    public Guid AccountId { get; private set; }

    public Guid IncomeTransactionId { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public static ThirdPartyReceivablePayment Create(
        Guid receivableId,
        Guid userId,
        decimal amount,
        DateTime receivedAt,
        Guid accountId,
        Guid incomeTransactionId)
    {
        if (receivableId == Guid.Empty || userId == Guid.Empty)
            throw new DomainException("Recebível e usuário são obrigatórios.");

        return new ThirdPartyReceivablePayment
        {
            Id = Guid.NewGuid(),
            ReceivableId = receivableId,
            UserId = userId,
            Amount = Money.EnsurePositive(amount, "Valor recebido"),
            ReceivedAt = UtcDateTime.Normalize(receivedAt),
            AccountId = accountId,
            IncomeTransactionId = incomeTransactionId,
            CreatedAt = DateTime.UtcNow
        };
    }
}