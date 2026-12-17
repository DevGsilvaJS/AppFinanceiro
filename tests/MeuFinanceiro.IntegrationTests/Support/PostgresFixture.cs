using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Features.Auth;

namespace MeuFinanceiro.IntegrationTests.Support;

public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Password = "Senha#Forte1";

    public MeuFinanceiroApiFactory Factory { get; private set; } = null!;

    public HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var connectionString = await TestDatabase.PrepareAsync();
        Factory = new MeuFinanceiroApiFactory(connectionString);
        Client = Factory.CreateClient();
    }

    public async Task<HttpClient> RegisterClientAsync(string? email = null, string? fullName = null)
    {
        var suffix = Guid.NewGuid().ToString("N");
        var client = Factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest(
                fullName ?? $"Usuário {suffix}",
                email ?? $"{suffix}@example.com",
                Password,
                Password),
            ApiJson.Options);

        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(ApiJson.Options);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await Factory.DisposeAsync();
    }
}
