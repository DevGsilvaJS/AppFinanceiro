namespace MeuFinanceiro.Domain.Common;

public static class Money
{
    public const int Precision = 18;
    public const int Scale = 2;
    public const decimal MaxAbsoluteValue = 9_999_999_999_999_999.99m;

    public static decimal Ensure(decimal value, string fieldName)
    {
        if (ScaleOf(value) > Scale)
            throw new DomainException($"{fieldName} deve ter no máximo {Scale} casas decimais.");

        if (value > MaxAbsoluteValue || value < -MaxAbsoluteValue)
            throw new DomainException($"{fieldName} está fora do intervalo permitido.");

        return value;
    }

    public static decimal EnsurePositive(decimal value, string fieldName)
    {
        if (value <= 0)
            throw new DomainException($"{fieldName} deve ser maior que zero.");

        return Ensure(value, fieldName);
    }

    private static int ScaleOf(decimal value) => (decimal.GetBits(value)[3] >> 16) & 0xFF;
}
