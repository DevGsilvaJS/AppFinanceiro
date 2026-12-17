namespace MeuFinanceiro.Domain.Common;

public static class TextRules
{
    public static string Required(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{field} é obrigatório.");

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new DomainException($"{field} deve ter no máximo {maxLength} caracteres.");

        return normalized;
    }

    public static string? Optional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var normalized = value.Trim();
        if (normalized.Length > maxLength)
            throw new DomainException($"{field} deve ter no máximo {maxLength} caracteres.");

        return normalized;
    }

    public static string Email(string? value, int maxLength)
    {
        var email = Required(value, "E-mail", maxLength).ToLowerInvariant();
        if (!IsEmail(email))
            throw new DomainException("E-mail inválido.");

        return email;
    }

    public static string Color(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Cor é obrigatória.");

        var color = value.Trim().ToUpperInvariant();
        if (color.Length != 7 || color[0] != '#' || !IsHex(color.AsSpan(1)))
            throw new DomainException("Cor deve estar no formato #RRGGBB.");

        return color;
    }

    private static bool IsEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 0 || at != email.LastIndexOf('@'))
            return false;

        var domain = email[(at + 1)..];
        return domain.Contains('.')
            && !domain.StartsWith('.')
            && !domain.EndsWith('.')
            && !email.Contains(' ');
    }

    private static bool IsHex(ReadOnlySpan<char> value)
    {
        if (value.Length != 6)
            return false;

        foreach (var character in value)
        {
            var isDigit = character is >= '0' and <= '9';
            var isLetter = character is >= 'A' and <= 'F';
            if (!isDigit && !isLetter)
                return false;
        }

        return true;
    }
}
