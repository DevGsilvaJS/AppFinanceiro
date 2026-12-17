using System.Security.Claims;
using MeuFinanceiro.Application.Abstractions;
using Microsoft.AspNetCore.Authentication;

namespace MeuFinanceiro.API.Authentication;

public static class AuthenticationConfiguration
{
    public static IServiceCollection AddMeuFinanceiroAuth(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        _ = AuthSettings.From(configuration);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddAuthentication(BearerAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, BearerAuthenticationHandler>(
                BearerAuthenticationHandler.SchemeName,
                _ => { });
        services.AddAuthorization();
        return services;
    }

    public static IApplicationBuilder UseMeuFinanceiroAuth(this IApplicationBuilder app)
    {
        return app.Use(async (context, next) =>
        {
            var header = context.Request.Headers.Authorization.ToString();
            const string prefix = "Bearer ";
            if (header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                var configuration = context.RequestServices.GetRequiredService<IConfiguration>();
                var settings = AuthSettings.From(configuration);
                if (AccessTokenProtector.TryRead(header[prefix.Length..].Trim(), settings.SigningKey, out var payload)
                    && payload is not null
                    && payload.Iss == settings.Issuer
                    && payload.Aud == settings.Audience
                    && Guid.TryParse(payload.Sub, out var userId)
                    && Guid.TryParse(payload.TenantId, out var tenantId)
                    && userId != Guid.Empty
                    && tenantId != Guid.Empty)
                {
                    var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    if (payload.Nbf <= now && payload.Exp > now)
                    {
                        var claims = new[]
                        {
                            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                            new Claim("tenant_id", payload.TenantId),
                            new Claim(ClaimTypes.Email, payload.Email),
                            new Claim(ClaimTypes.Name, payload.Name)
                        };
                        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Bearer"));
                    }
                }
            }

            await next(context);
        });
    }
}
