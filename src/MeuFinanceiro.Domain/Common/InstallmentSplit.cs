namespace MeuFinanceiro.Domain.Common;

public static class InstallmentSplit
{
    public static IReadOnlyList<decimal> Split(decimal total, int count)
    {
        if (count < 1)
            throw new DomainException("A quantidade de parcelas deve ser pelo menos 1.");

        var cents = decimal.ToInt64(total * 100m);
        var baseCents = cents / count;
        var remainder = cents % count;

        return Enumerable.Range(0, count)
            .Select(index => (baseCents + (index == 0 ? remainder : 0)) / 100m)
            .ToArray();
    }
}
