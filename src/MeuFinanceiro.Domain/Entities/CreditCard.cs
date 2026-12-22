using MeuFinanceiro.Domain.Common;

namespace MeuFinanceiro.Domain.Entities;

public sealed class CreditCard
{
    public const int NameMaxLength = 80;
    public const int MinDay = 1;
    public const int MaxDay = 28;

    private CreditCard()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string Name { get; private set; } = null!;

    public string Color { get; private set; } = null!;

    public decimal Limit { get; private set; }

    public int ClosingDay { get; private set; }

    public int DueDay { get; private set; }

    public int? PriorClosingDay { get; private set; }

    public int? PriorDueDay { get; private set; }

    public int? ScheduleEffectiveYear { get; private set; }

    public int? ScheduleEffectiveMonth { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public bool IsActive { get; private set; }

    public const string DefaultColor = "#146B52";

    public static CreditCard Create(Guid userId, string name, decimal limit, int closingDay, int dueDay, string color)
    {
        if (userId == Guid.Empty)
            throw new DomainException("Usuário é obrigatório.");

        if (limit <= 0)
            throw new DomainException("Limite deve ser maior que zero.");

        return new CreditCard
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Name = TextRules.Required(name, "Nome", NameMaxLength),
            Color = TextRules.Color(color),
            Limit = Money.EnsurePositive(limit, "Limite"),
            ClosingDay = Day(closingDay, "Dia de fechamento"),
            DueDay = Day(dueDay, "Dia de vencimento"),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };
    }

    public void EnsureWithinLimit(decimal committed, decimal purchase)
    {
        if (committed < 0 || purchase <= 0)
            throw new DomainException("Não foi possível calcular o limite do cartão.");

        if (committed + purchase > Limit)
            throw new DomainException("O valor ultrapassa o limite disponível do cartão.");
    }

    public void Update(string name, string color, decimal limit, int closingDay, int dueDay, DateTime changedAtUtc)
    {
        Name = TextRules.Required(name, "Nome", NameMaxLength);
        Color = TextRules.Color(color);
        Limit = Money.EnsurePositive(limit, "Limite");

        var normalizedClosing = Day(closingDay, "Dia de fechamento");
        var normalizedDue = Day(dueDay, "Dia de vencimento");
        if (normalizedClosing != ClosingDay || normalizedDue != DueDay)
            RescheduleBilling(normalizedClosing, normalizedDue, changedAtUtc);
    }

    public int ClosingDayForStatement(int year, int month) =>
        UsesPriorSchedule(year, month) ? PriorClosingDay ?? ClosingDay : ClosingDay;

    public int DueDayForStatement(int year, int month) =>
        UsesPriorSchedule(year, month) ? PriorDueDay ?? DueDay : DueDay;

    private bool UsesPriorSchedule(int year, int month) =>
        ScheduleEffectiveYear is int effectiveYear
        && ScheduleEffectiveMonth is int effectiveMonth
        && (year < effectiveYear || (year == effectiveYear && month < effectiveMonth));

    private void RescheduleBilling(int newClosing, int newDue, DateTime changedAtUtc)
    {
        if (changedAtUtc.Kind != DateTimeKind.Utc)
            throw new DomainException("Data da alteração deve estar em UTC.");

        var nextMonth = new DateTime(changedAtUtc.Year, changedAtUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(1);

        if (ScheduleEffectiveYear is int effectiveYear
            && ScheduleEffectiveMonth is int effectiveMonth
            && (changedAtUtc.Year < effectiveYear
                || (changedAtUtc.Year == effectiveYear && changedAtUtc.Month < effectiveMonth)))
        {
            ClosingDay = newClosing;
            DueDay = newDue;
            return;
        }

        PriorClosingDay = ClosingDay;
        PriorDueDay = DueDay;
        ClosingDay = newClosing;
        DueDay = newDue;
        ScheduleEffectiveYear = nextMonth.Year;
        ScheduleEffectiveMonth = nextMonth.Month;
    }

    private static int Day(int day, string field)
    {
        if (day < MinDay || day > MaxDay)
            throw new DomainException($"{field} deve estar entre {MinDay} e {MaxDay}.");

        return day;
    }
}
