using System.Net;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.Accounts;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Application.Features.CreditCards;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Application.Features.ThirdParties;
using MeuFinanceiro.Application.Features.Transactions;
using MeuFinanceiro.Domain.Enums;
using MeuFinanceiro.IntegrationTests.Support;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class ThirdPartyEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Card_expense_keeps_the_third_party_across_installments()
    {
        var client = await fixture.RegisterClientAsync();
        var party = await CreatePartyAsync(client, "Mãe");
        var card = await CreateCardAsync(client);
        var category = await CreateCategoryAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                null,
                category.Id,
                "Farmácia",
                90m,
                EntryType.Expense,
                new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc),
                TransactionStatus.Completed,
                null,
                card.Id,
                3,
                party.Id),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<TransactionResponse>(ApiJson.Options);
        Assert.NotNull(created);
        Assert.Equal(party.Id, created.ThirdPartyId);

        var list = await client.GetAsync("/api/transactions?pageSize=20");
        var page = await list.Content.ReadFromJsonAsync<PagedResult<TransactionResponse>>(ApiJson.Options);
        Assert.NotNull(page);
        var parts = page.Items.Where(item => item.Description == "Farmácia").ToArray();
        Assert.Equal(3, parts.Length);
        Assert.All(parts, item => Assert.Equal(party.Id, item.ThirdPartyId));
    }

    [Fact]
    public async Task Third_party_on_an_account_expense_is_rejected()
    {
        var client = await fixture.RegisterClientAsync();
        var party = await CreatePartyAsync(client, "Mãe");
        var account = await CreateAccountAsync(client);
        var category = await CreateCategoryAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                account.Id,
                category.Id,
                "Farmácia",
                10m,
                EntryType.Expense,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null,
                null,
                1,
                party.Id),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("cartão", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Duplicate_name_is_rejected_and_rename_keeps_the_same_person()
    {
        var client = await fixture.RegisterClientAsync();
        var party = await CreatePartyAsync(client, "Mãe");

        var duplicate = await client.PostAsJsonAsync(
            "/api/third-parties",
            new CreateThirdPartyRequest("mãe"),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var renamed = await client.PutAsJsonAsync(
            $"/api/third-parties/{party.Id}",
            new UpdateThirdPartyRequest("Maria"),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        var body = await renamed.Content.ReadFromJsonAsync<ThirdPartyResponse>(ApiJson.Options);
        Assert.NotNull(body);
        Assert.Equal(party.Id, body.Id);
        Assert.Equal("Maria", body.Name);
    }

    [Fact]
    public async Task Person_with_expenses_cannot_be_deleted()
    {
        var client = await fixture.RegisterClientAsync();
        var party = await CreatePartyAsync(client, "Mãe");
        var card = await CreateCardAsync(client);
        var category = await CreateCategoryAsync(client);

        var purchase = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                null,
                category.Id,
                "Farmácia",
                10m,
                EntryType.Expense,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null,
                card.Id,
                1,
                party.Id),
            ApiJson.Options);
        purchase.EnsureSuccessStatusCode();

        var blocked = await client.DeleteAsync($"/api/third-parties/{party.Id}");
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var body = await blocked.Content.ReadAsStringAsync();
        Assert.Contains("despesas", body, StringComparison.OrdinalIgnoreCase);

        var removed = await client.DeleteAsync($"/api/third-parties/{(await CreatePartyAsync(client, "Pai")).Id}");
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
    }

    [Fact]
    public async Task Another_customer_cannot_use_the_person()
    {
        var owner = await fixture.RegisterClientAsync();
        var party = await CreatePartyAsync(owner, "Mãe");
        var other = await fixture.RegisterClientAsync();
        var card = await CreateCardAsync(other);
        var category = await CreateCategoryAsync(other);

        var response = await other.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                null,
                category.Id,
                "Farmácia",
                10m,
                EntryType.Expense,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null,
                card.Id,
                1,
                party.Id),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task<ThirdPartyResponse> CreatePartyAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync(
            "/api/third-parties",
            new CreateThirdPartyRequest(name),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        var party = await response.Content.ReadFromJsonAsync<ThirdPartyResponse>(ApiJson.Options);
        return party ?? throw new InvalidOperationException("O terceiro de teste não foi criado.");
    }

    private static async Task<CreditCardResponse> CreateCardAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/credit-cards",
            new CreateCreditCardRequest("Nubank", CreditCard.DefaultColor, 1000m, 3, 10),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        var card = await response.Content.ReadFromJsonAsync<CreditCardResponse>(ApiJson.Options);
        return card ?? throw new InvalidOperationException("O cartão de teste não foi criado.");
    }

    private static async Task<CategoryResponse> CreateCategoryAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest("Mercado", EntryType.Expense, "#336699", "tag"),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        var category = await response.Content.ReadFromJsonAsync<CategoryResponse>(ApiJson.Options);
        return category ?? throw new InvalidOperationException("A categoria de teste não foi criada.");
    }

    private static async Task<AccountResponse> CreateAccountAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Conta corrente", AccountType.Checking, 0m, "1234", "56789-0"),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        var account = await response.Content.ReadFromJsonAsync<AccountResponse>(ApiJson.Options);
        return account ?? throw new InvalidOperationException("A conta de teste não foi criada.");
    }
}
