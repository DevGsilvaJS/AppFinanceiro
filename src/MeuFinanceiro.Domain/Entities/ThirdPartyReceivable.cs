using MeuFinanceiro.Domain.Common;
using MeuFinanceiro.Domain.Enums;

namespace MeuFinanceiro.Domain.Entities;

public sealed class ThirdPartyReceivable
{
    private readonly List<ThirdPartyReceivablePayment> _payments = [];

    private ThirdPartyReceivable()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public Guid TransactionId { get; private set; }

    public Guid ThirdPartyId { get; private set; }

    public decimal AmountDue { get; private set; }

    public decimal AmountReceived { get; private set; }

    public ThirdPartyReceivableStatus Status { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public IReadOnlyList<ThirdPartyReceivablePayment> Payments => _payments;

    public static ThirdPartyReceivable Create(Transaction expense, ThirdParty party)
    {
        ArgumentNullException.ThrowIfNull(expense);
        ArgumentNullException.ThrowIfNull(party);

        if (expense.CreditCardId is null)
            throw new DomainException("Recebível de terceiro exige despesa no cartão.");

        if (expense.ThirdPartyId != party.Id)
            throw new DomainException("Despesa e terceiro não correspondem.");

        if (expense.UserId != party.UserId)
            throw new DomainException("Despesa e terceiro devem pertencer ao mesmo usuário.");

        var now = DateTime.UtcNow;

        return new ThirdPartyReceivable
        {
            Id = Guid.NewGuid(),
            UserId = expense.UserId,
            TransactionId = expense.Id,
            ThirdPartyId = party.Id,
            AmountDue = expense.Amount,
            AmountReceived = 0m,
            Status = ThirdPartyReceivableStatus.Pending,
            CreatedAt = now,
            UpdatedAt = now
        };
    }

    public decimal Remaining => AmountDue - AmountReceived;

    public ThirdPartyReceivablePayment RegisterPayment(
        decimal amount,
        DateTime receivedAt,
        Account account,
        Guid incomeTransactionId)
    {
        if (account.UserId != UserId)
            throw new DomainException("A conta informada não pertence ao usuário.");

        if (account.Type != AccountType.Checking)
            throw new DomainException("O recebimento deve entrar em uma conta corrente.");

        if (!account.IsActive)
            throw new DomainException("A conta informada está inativa.");

        if (Status == ThirdPartyReceivableStatus.Received)
            throw new DomainException("Esta parcela já foi recebida integralmente.");

        var paymentAmount = Money.EnsurePositive(amount, "Valor recebido");
        if (paymentAmount > Remaining)
            throw new DomainException("O valor recebido ultrapassa o saldo pendente.");

        var payment = ThirdPartyReceivablePayment.Create(
            Id,
            UserId,
            paymentAmount,
            receivedAt,
            account.Id,
            incomeTransactionId);

        _payments.Add(payment);
        AmountReceived += paymentAmount;
        RefreshStatus();
        UpdatedAt = DateTime.UtcNow;
        return payment;
    }

    public void Reactivate()
    {
        if (Status != ThirdPartyReceivableStatus.Received && Status != ThirdPartyReceivableStatus.PartiallyReceived)
            throw new DomainException("Só é possível reativar parcelas já recebidas.");

        AmountReceived = 0m;
        Status = ThirdPartyReceivableStatus.Pending;
        UpdatedAt = DateTime.UtcNow;
    }

    internal void AttachPayments(IEnumerable<ThirdPartyReceivablePayment> payments)
    {
        _payments.Clear();
        _payments.AddRange(payments);
    }

    private void RefreshStatus()
    {
        if (AmountReceived <= 0m)
            Status = ThirdPartyReceivableStatus.Pending;
        else if (AmountReceived >= AmountDue)
            Status = ThirdPartyReceivableStatus.Received;
        else
            Status = ThirdPartyReceivableStatus.PartiallyReceived;
    }
}