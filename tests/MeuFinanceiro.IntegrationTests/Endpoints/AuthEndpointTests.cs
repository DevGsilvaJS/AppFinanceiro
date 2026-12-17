using System.Net;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.Accounts;
using MeuFinanceiro.Application.Features.Auth;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Domain.Enums;
using MeuFinanceiro.IntegrationTests.Support;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class AuthEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Register_then_login_returns_access_for_that_client()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        var register = await fixture.Client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Ana Silva", email, PostgresFixture.Password, PostgresFixture.Password),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var created = await register.Content.ReadFromJsonAsync<AuthResponse>(ApiJson.Options);
        Assert.NotNull(created);
        Assert.Equal("Ana Silva", created.User.Name);
        Assert.Equal(email, created.User.Email);
        Assert.False(string.IsNullOrWhiteSpace(created.AccessToken));

        var login = await fixture.Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email.ToUpperInvariant(), PostgresFixture.Password),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var session = await login.Content.ReadFromJsonAsync<AuthResponse>(ApiJson.Options);
        Assert.NotNull(session);
        Assert.Equal(created.User.Id, session.User.Id);
    }

    [Fact]
    public async Task Register_rejects_a_weak_password_and_a_mismatched_confirmation()
    {
        var weak = await fixture.Client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Ana Silva", $"{Guid.NewGuid():N}@example.com", "senhafraca", "senhafraca"),
            ApiJson.Options);
        var mismatch = await fixture.Client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Ana Silva", $"{Guid.NewGuid():N}@example.com", PostgresFixture.Password, "Outra#Senha1"),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);
        Assert.Contains("maiúscula", await weak.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
        Assert.Contains("não confere", await mismatch.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Register_rejects_a_duplicate_email()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        var request = new RegisterRequest("Ana Silva", email, PostgresFixture.Password, PostgresFixture.Password);

        var first = await fixture.Client.PostAsJsonAsync("/api/auth/register", request, ApiJson.Options);
        var second = await fixture.Client.PostAsJsonAsync("/api/auth/register", request, ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Register_seeds_the_default_categories_for_the_new_client()
    {
        var client = await fixture.RegisterClientAsync();
        var page = await client.GetFromJsonAsync<PagedResult<CategoryResponse>>(
            "/api/categories?page=1&pageSize=100",
            ApiJson.Options);

        Assert.NotNull(page);
        Assert.Equal(DefaultCategories.TotalCount, page.TotalCount);
        Assert.Contains(page.Items, category => category.Name == "Moradia" && category.Type == EntryType.Expense);
        Assert.Contains(page.Items, category => category.Name == "Salário" && category.Type == EntryType.Income);
    }

    [Fact]
    public async Task Login_rejects_an_unknown_password()
    {
        var email = $"{Guid.NewGuid():N}@example.com";
        await fixture.RegisterClientAsync(email);

        var response = await fixture.Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(email, "Senha#Errada1"),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Clients_only_see_their_own_accounts()
    {
        var first = await fixture.RegisterClientAsync();
        var second = await fixture.RegisterClientAsync();

        var created = await first.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Carteira", AccountType.Wallet, 10m),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var hidden = await second.GetFromJsonAsync<PagedResult<AccountResponse>>("/api/accounts", ApiJson.Options);
        var visible = await first.GetFromJsonAsync<PagedResult<AccountResponse>>("/api/accounts", ApiJson.Options);

        Assert.NotNull(hidden);
        Assert.NotNull(visible);
        Assert.Equal(0, hidden.TotalCount);
        Assert.Equal(1, visible.TotalCount);
    }
}
