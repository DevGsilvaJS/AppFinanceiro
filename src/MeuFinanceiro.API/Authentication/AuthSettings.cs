namespace MeuFinanceiro.API.Authentication;

internal sealed record AuthSettings(string Issuer, string Audience, string SigningKey, int AccessTokenMinutes)
{
    public static AuthSettings From(IConfiguration configuration)
    {
        var issuer = configuration["Auth:Issuer"];
        var audience = configuration["Auth:Audience"];
        var signingKey = configuration["Auth:SigningKey"];
        var minutes = configuration.GetValue("Auth:AccessTokenMinutes", 720);

        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
            throw new InvalidOperationException("Auth:Issuer e Auth:Audience são obrigatórios.");

        if (string.IsNullOrWhiteSpace(signingKey) || signingKey.Length < 32)
            throw new InvalidOperationException("Auth:SigningKey deve ter pelo menos 32 caracteres.");

        if (minutes <= 0)
            throw new InvalidOperationException("Auth:AccessTokenMinutes deve ser maior que zero.");

        return new AuthSettings(issuer, audience, signingKey, minutes);
    }
}
