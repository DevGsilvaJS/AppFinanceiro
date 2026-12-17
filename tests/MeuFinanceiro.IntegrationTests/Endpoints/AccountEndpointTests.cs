using System.Net;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.Accounts;
using MeuFinanceiro.Domain.Enums;
using MeuFinanceiro.Infrastructure.Persistence;
using MeuFinanceiro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class AccountEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Post_and_get_round_trip_the_account()
    {
        var client = await fixture.RegisterClientAsync();
        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Carteira", AccountType.Wallet, 10.25m),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<AccountResponse>(ApiJson.Options);
        Assert.NotNull(created);
        Assert.Equal("Carteira", created.Name);
        Assert.Equal(10.25m, created.InitialBalance);
        Assert.True(created.IsActive);
        Assert.Equal(DateTimeKind.Utc, created.CreatedAt.Kind);

        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<MeuFinanceiroDbContext>();
            var stored = await context.Accounts.SingleAsync(account => account.Id == created.Id);
            Assert.Equal(10.25m, stored.InitialBalance);
            Assert.Equal(DateTimeKind.Utc, stored.CreatedAt.Kind);
            Assert.Equal(AccountType.Wallet, stored.Type);
        }

        var listResponse = await client.GetAsync("/api/accounts?page=1&pageSize=20");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResult<AccountResponse>>(ApiJson.Options);
        Assert.NotNull(page);
        Assert.Equal(1, page.TotalCount);
        Assert.Contains(page.Items, account => account.Id == created.Id);
    }

    [Fact]
    public async Task Get_paginates_accounts()
    {
        var client = await fixture.RegisterClientAsync();
        foreach (var name in new[] { "A", "B", "C" })
        {
            var response = await client.PostAsJsonAsync(
                "/api/accounts",
                new CreateAccountRequest(name, AccountType.Checking, 0m, "1234", $"1000-{name}"),
                ApiJson.Options);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var listResponse = await client.GetAsync("/api/accounts?page=1&pageSize=2");
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResult<AccountResponse>>(ApiJson.Options);

        Assert.NotNull(page);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(1, page.Page);
        Assert.Equal(2, page.PageSize);
    }

    [Fact]
    public async Task Post_rejects_an_invalid_payload()
    {
        var client = await fixture.RegisterClientAsync();
        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("", AccountType.Wallet, 10m),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Post_checking_account_requires_and_returns_agency_and_number()
    {
        var client = await fixture.RegisterClientAsync();
        var missing = await client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Corrente", AccountType.Checking, 0m),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Contains("Agência", await missing.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Corrente", AccountType.Checking, 25m, " 1234 ", " 56789-0 "),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<AccountResponse>(ApiJson.Options);
        Assert.NotNull(created);
        Assert.Equal("1234", created.Agency);
        Assert.Equal("56789-0", created.AccountNumber);
    }

    [Fact]
    public async Task Post_requires_authentication()
    {
        var response = await fixture.Client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Carteira", AccountType.Savings, 0m),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Get_rejects_a_page_size_above_the_limit()
    {
        var client = await fixture.RegisterClientAsync();
        var response = await client.GetAsync("/api/accounts?page=1&pageSize=101");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
