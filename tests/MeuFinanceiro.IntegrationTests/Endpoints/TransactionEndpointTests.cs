using System.Net;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.Accounts;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Application.Features.Transactions;
using MeuFinanceiro.Domain.Enums;
using MeuFinanceiro.Infrastructure.Persistence;
using MeuFinanceiro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class TransactionEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Post_and_get_round_trip_the_transaction()
    {
        var client = await fixture.RegisterClientAsync();
        var account = await CreateAccountAsync(client);
        var category = await CreateCategoryAsync(client, "Salário extra", EntryType.Income);
        var date = new DateTime(2026, 12, 16, 15, 30, 0, DateTimeKind.Utc);

        var response = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                account.Id,
                category.Id,
                "Pagamento",
                99.90m,
                EntryType.Income,
                date,
                TransactionStatus.Completed,
                "Mensal"),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<TransactionResponse>(ApiJson.Options);
        Assert.NotNull(created);
        Assert.Equal(99.90m, created.Amount);
        Assert.Equal(date, created.Date);
        Assert.Equal(DateTimeKind.Utc, created.Date.Kind);
        Assert.Equal("Mensal", created.Notes);
        Assert.NotEqual(Guid.Empty, created.CreatedByUserId);
        Assert.StartsWith("Usuário ", created.CreatedByName);

        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<MeuFinanceiroDbContext>();
            var stored = await context.Transactions.SingleAsync(transaction => transaction.Id == created.Id);
            Assert.Equal(99.90m, stored.Amount);
            Assert.Equal(DateTimeKind.Utc, stored.Date.Kind);
            Assert.Equal(DateTimeKind.Utc, stored.CreatedAt.Kind);
            Assert.Equal(account.Id, stored.AccountId);
            Assert.Equal(category.Id, stored.CategoryId);
            Assert.Equal(created.CreatedByUserId, stored.CreatedByUserId);
        }

        var listResponse = await client.GetAsync("/api/transactions");
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResult<TransactionResponse>>(ApiJson.Options);
        Assert.NotNull(page);
        Assert.Contains(page.Items, transaction => transaction.Id == created.Id);
    }

    [Fact]
    public async Task Post_rejects_a_category_of_a_different_type()
    {
        var client = await fixture.RegisterClientAsync();
        var account = await CreateAccountAsync(client);
        var category = await CreateCategoryAsync(client, "Mercado", EntryType.Expense);

        var response = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                account.Id,
                category.Id,
                "Salário",
                10m,
                EntryType.Income,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("tipo da categoria", body, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<AccountResponse> CreateAccountAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Corrente", AccountType.Checking, 0m, "1234", "56789-0"),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        var account = await response.Content.ReadFromJsonAsync<AccountResponse>(ApiJson.Options);
        return account ?? throw new InvalidOperationException("A conta de teste não foi criada.");
    }

    private static async Task<CategoryResponse> CreateCategoryAsync(HttpClient client, string name, EntryType type)
    {
        var response = await client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest(name, type, "#336699", "tag"),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        var category = await response.Content.ReadFromJsonAsync<CategoryResponse>(ApiJson.Options);
        return category ?? throw new InvalidOperationException("A categoria de teste não foi criada.");
    }
}
