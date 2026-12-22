using System.Net;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Application.Features.CreditCards;
using MeuFinanceiro.Domain.Entities;
using MeuFinanceiro.Application.Features.Transactions;
using MeuFinanceiro.Domain.Enums;
using MeuFinanceiro.IntegrationTests.Support;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class CreditCardEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Card_expense_can_be_paid_in_full_or_in_installments()
    {
        var client = await fixture.RegisterClientAsync();
        var card = await CreateCardAsync(client, 1000m);
        var category = await CreateCategoryAsync(client);
        var date = new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc);

        var sight = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                null,
                category.Id,
                "Farmácia",
                40m,
                EntryType.Expense,
                date,
                TransactionStatus.Completed,
                null,
                card.Id,
                1),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, sight.StatusCode);
        var sightBody = await sight.Content.ReadFromJsonAsync<TransactionResponse>(ApiJson.Options);
        Assert.NotNull(sightBody);
        Assert.Null(sightBody.AccountId);
        Assert.Equal(card.Id, sightBody.CreditCardId);
        Assert.Equal(1, sightBody.InstallmentCount);
        Assert.Null(sightBody.InstallmentGroupId);

        var installment = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                null,
                category.Id,
                "Geladeira",
                100m,
                EntryType.Expense,
                date,
                TransactionStatus.Completed,
                null,
                card.Id,
                3),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, installment.StatusCode);

        var list = await client.GetAsync("/api/transactions?pageSize=20");
        var page = await list.Content.ReadFromJsonAsync<PagedResult<TransactionResponse>>(ApiJson.Options);
        Assert.NotNull(page);
        var parts = page.Items.Where(item => item.Description == "Geladeira").OrderBy(item => item.InstallmentNumber).ToArray();
        Assert.Equal(3, parts.Length);
        Assert.Equal([33.34m, 33.33m, 33.33m], parts.Select(item => item.Amount));
        Assert.Equal(new DateTime(2027, 2, 17, 12, 0, 0, DateTimeKind.Utc), parts[2].Date);
        Assert.Equal(140m, page.Items.Where(item => item.CreditCardId == card.Id).Sum(item => item.Amount));
    }

    [Fact]
    public async Task Installments_without_a_card_are_rejected()
    {
        var client = await fixture.RegisterClientAsync();
        var category = await CreateCategoryAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                Guid.NewGuid(),
                category.Id,
                "Geladeira",
                100m,
                EntryType.Expense,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null,
                null,
                3),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("cartão", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Update_credit_card_persists_name_color_and_limit()
    {
        var client = await fixture.RegisterClientAsync();
        var card = await CreateCardAsync(client, 500m);

        var response = await client.PutAsJsonAsync(
            $"/api/credit-cards/{card.Id}",
            new UpdateCreditCardRequest("Inter", "#2563EB", 750m, 5, 12),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<CreditCardResponse>(ApiJson.Options);
        Assert.NotNull(updated);
        Assert.Equal("Inter", updated.Name);
        Assert.Equal("#2563EB", updated.Color);
        Assert.Equal(750m, updated.Limit);
        Assert.Equal(5, updated.ClosingDay);
        Assert.Equal(12, updated.DueDay);
    }

    [Fact]
    public async Task Purchase_above_the_available_limit_is_rejected()
    {
        var client = await fixture.RegisterClientAsync();
        var card = await CreateCardAsync(client, 50m);
        var category = await CreateCategoryAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                null,
                category.Id,
                "Notebook",
                50.01m,
                EntryType.Expense,
                DateTime.UtcNow,
                TransactionStatus.Completed,
                null,
                card.Id,
                1),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("limite", body, StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<CreditCardResponse> CreateCardAsync(HttpClient client, decimal limit)
    {
        var response = await client.PostAsJsonAsync(
            "/api/credit-cards",
            new CreateCreditCardRequest("Nubank", CreditCard.DefaultColor, limit, 3, 10),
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
}
