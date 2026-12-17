using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MeuFinanceiro.Application.Abstractions;

namespace MeuFinanceiro.API.Authentication;

internal sealed class JwtAccessTokenIssuer(IConfiguration configuration) : IAccessTokenIssuer
{
    public string Issue(Guid userId, string email, string name, Guid tenantId)
    {
        var settings = AuthSettings.From(configuration);
        var now = DateTimeOffset.UtcNow;
        var payload = new AccessTokenPayload(
            userId.ToString(),
            email,
            name,
            tenantId.ToString(),
            settings.Issuer,
            settings.Audience,
            now.ToUnixTimeSeconds(),
            now.AddMinutes(settings.AccessTokenMinutes).ToUnixTimeSeconds());

        var header = AccessTokenProtector.Encode(new { alg = "HS256", typ = "JWT" });
        var body = AccessTokenProtector.Encode(payload);
        var signature = AccessTokenProtector.Sign($"{header}.{body}", settings.SigningKey);
        return $"{header}.{body}.{signature}";
    }
}

internal sealed record AccessTokenPayload(
    string Sub,
    string Email,
    string Name,
    string TenantId,
    string Iss,
    string Aud,
    long Nbf,
    long Exp);

internal static class AccessTokenProtector
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static string Encode<T>(T value)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions);
        return Base64Url(json);
    }

    public static bool TryRead(string token, string signingKey, out AccessTokenPayload? payload)
    {
        payload = null;
        var parts = token.Split('.');
        if (parts.Length != 3)
            return false;

        var expected = Sign($"{parts[0]}.{parts[1]}", signingKey);
        var actual = Encoding.UTF8.GetBytes(parts[2]);
        var provided = Encoding.UTF8.GetBytes(expected);
        if (actual.Length != provided.Length || !CryptographicOperations.FixedTimeEquals(actual, provided))
            return false;

        try
        {
            var json = Base64UrlDecode(parts[1]);
            payload = JsonSerializer.Deserialize<AccessTokenPayload>(json, JsonOptions);
            return payload is not null;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static string Sign(string content, string signingKey)
    {
        var key = Encoding.UTF8.GetBytes(signingKey);
        var data = Encoding.UTF8.GetBytes(content);
        return Base64Url(HMACSHA256.HashData(key, data));
    }

    private static string Base64Url(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        return Convert.FromBase64String(padded);
    }
}
