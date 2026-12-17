namespace MeuFinanceiro.Domain.Common;

public static class Enumeration
{
    public static void EnsureDefined<TEnum>(TEnum value, string field)
        where TEnum : struct, Enum
    {
        if (!Enum.IsDefined(value))
            throw new DomainException($"{field} é inválido.");
    }
}
