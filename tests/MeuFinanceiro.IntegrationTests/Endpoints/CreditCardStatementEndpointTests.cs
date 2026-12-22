using System.Net;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Features.Accounts;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Application.Features.CreditCards;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Application.Features.ThirdParties;
using MeuFinanceiro.Application.Features.ThirdPartyReceivables;
using MeuFinanceiro.Application.Features.Transactions;
using MeuFinanceiro.Domain.Enums;
using MeuFinanceiro.IntegrationTests.Support;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class CreditCardStatementEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Statement_splits_personal_and_third_party_and_can_receive()
    {
        var client = await fixture.RegisterClientAsync();
        var party = await CreatePartyAsync(client, "Mãe");
        var card = await CreateCardAsync(client);
        var checking = await CreateAccountAsync(client);
        var updated = await client.PutAsJsonAsync(
            $"/api/third-parties/{party.Id}",
            new UpdateThirdPartyRequest(party.Name, checking.Id),
            ApiJson.Options);
        updated.EnsureSuccessStatusCode();

        var category = await CreateCategoryAsync(client);
        var purchaseDate = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

        var purchase = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                null,
                category.Id,
                "Farmácia",
                60m,
                EntryType.Expense,
                purchaseDate,
                TransactionStatus.Completed,
                null,
                card.Id,
                1,
                party.Id),
            ApiJson.Options);
        purchase.EnsureSuccessStatusCode();

        var statementResponse = await client.GetAsync(
            $"/api/credit-cards/{card.Id}/statement?year=2026&month=12");
        Assert.Equal(HttpStatusCode.OK, statementResponse.StatusCode);

        var statement = await statementResponse.Content.ReadFromJsonAsync<CreditCardStatementResponse>(ApiJson.Options);
        Assert.NotNull(statement);
        Assert.Empty(statement.PersonalLines);
        Assert.Single(statement.ThirdPartyLines);
        Assert.Equal(60m, statement.ThirdPartyTotal);
        Assert.Equal(60m, statement.ThirdPartyPendingTotal);

        var receivableId = statement.ThirdPartyLines[0].Receivable!.Id;
        var receive = await client.PostAsJsonAsync(
            $"/api/third-party-receivables/{receivableId}/receive",
            new ReceiveThirdPartyReceivableRequest(null, null, null),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.OK, receive.StatusCode);
        var received = await receive.Content.ReadFromJsonAsync<ThirdPartyReceivableResponse>(ApiJson.Options);
        Assert.NotNull(received);
        Assert.Equal(ThirdPartyReceivableStatus.Received, received.Status);
        Assert.Single(received.Payments);

        var refreshed = await client.GetAsync($"/api/credit-cards/{card.Id}/statement?year=2026&month=12");
        var after = await refreshed.Content.ReadFromJsonAsync<CreditCardStatementResponse>(ApiJson.Options);
        Assert.NotNull(after);
        Assert.Equal(0m, after.ThirdPartyPendingTotal);
    }

    private static async Task<ThirdPartyResponse> CreatePartyAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync(
            "/api/third-parties",
            new CreateThirdPartyRequest(name),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ThirdPartyResponse>(ApiJson.Options))!;
    }

    private static async Task<CreditCardResponse> CreateCardAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/credit-cards",
            new CreateCreditCardRequest("Nubank", CreditCard.DefaultColor, 1000m, 3, 10),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreditCardResponse>(ApiJson.Options))!;
    }

    private static async Task<CategoryResponse> CreateCategoryAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest("Mercado", EntryType.Expense, "#336699", "tag"),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CategoryResponse>(ApiJson.Options))!;
    }

    private static async Task<AccountResponse> CreateAccountAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Conta corrente", AccountType.Checking, 0m, "1234", "56789-0"),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AccountResponse>(ApiJson.Options))!;
    }
}