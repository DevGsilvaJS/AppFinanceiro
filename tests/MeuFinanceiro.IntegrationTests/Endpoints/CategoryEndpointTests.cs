using System.Net;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Domain.Enums;
using MeuFinanceiro.IntegrationTests.Support;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class CategoryEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Post_and_get_round_trip_the_category()
    {
        var client = await fixture.RegisterClientAsync();
        var response = await client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest("Salário extra", EntryType.Income, "#00ff00", "cash"),
            ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CategoryResponse>(ApiJson.Options);
        Assert.NotNull(created);
        Assert.Equal("Salário extra", created.Name);
        Assert.Equal("#00FF00", created.Color);
        Assert.Equal("cash", created.Icon);
        Assert.Equal(EntryType.Income, created.Type);

        var listResponse = await client.GetAsync("/api/categories?page=1&pageSize=100");
        var page = await listResponse.Content.ReadFromJsonAsync<PagedResult<CategoryResponse>>(ApiJson.Options);
        Assert.NotNull(page);
        Assert.Contains(page.Items, category => category.Id == created.Id);
    }

    [Fact]
    public async Task List_adds_missing_defaults_without_duplicating_existing_names()
    {
        var client = await fixture.RegisterClientAsync();
        var extra = await client.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest("Mercado", EntryType.Expense, "#112233", "cart"),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, extra.StatusCode);

        var page = await client.GetFromJsonAsync<PagedResult<CategoryResponse>>(
            "/api/categories?page=1&pageSize=100",
            ApiJson.Options);

        Assert.NotNull(page);
        Assert.Equal(DefaultCategories.TotalCount + 1, page.TotalCount);
        Assert.Contains(page.Items, category => category.Name == "Mercado" && category.Type == EntryType.Expense);
        Assert.Contains(page.Items, category => category.Name == "Moradia" && category.Type == EntryType.Expense);
        Assert.Single(page.Items, category => category.Name == "Salário" && category.Type == EntryType.Income);
    }

    [Fact]
    public async Task Post_rejects_a_duplicate_name_for_the_same_type()
    {
        var client = await fixture.RegisterClientAsync();
        var request = new CreateCategoryRequest("Mercado", EntryType.Expense, "#112233", "cart");

        var first = await client.PostAsJsonAsync("/api/categories", request, ApiJson.Options);
        var second = await client.PostAsJsonAsync("/api/categories", request, ApiJson.Options);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }
}
