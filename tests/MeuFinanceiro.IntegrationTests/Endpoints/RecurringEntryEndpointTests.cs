using System.Net;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.Accounts;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Application.Features.RecurringEntries;
using MeuFinanceiro.Application.Features.Transactions;
using MeuFinanceiro.Domain.Enums;
using MeuFinanceiro.IntegrationTests.Support;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class RecurringEntryEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Fixed_expense_is_listed_and_posted_for_the_current_month()
    {
        var client = await fixture.RegisterClientAsync();
        var account = await CreateAccountAsync(client, AccountType.Wallet, "Carteira");
        var category = await CreateCategoryAsync(client, "Aluguel fixo", EntryType.Expense);
        var today = DateTime.UtcNow;

        var created = await CreateFixedAsync(
            client,
            account.Id,
            category.Id,
            "Aluguel",
            1500m,
            EntryType.Expense,
            today,
            today.Day);

        var entriesResponse = await client.GetAsync("/api/recurring-entries?pageSize=20");
        Assert.Equal(HttpStatusCode.OK, entriesResponse.StatusCode);
        var entries = await entriesResponse.Content.ReadFromJsonAsync<PagedResult<RecurringEntryResponse>>(ApiJson.Options);
        Assert.NotNull(entries);
        var entry = Assert.Single(entries.Items);
        Assert.Equal("Aluguel", entry.Description);
        Assert.Equal(today.Day, entry.PostingDay);
        Assert.Equal(account.Id, entry.AccountId);

        var occurrencesResponse = await client.GetAsync("/api/recurring-entries/occurrences");
        var occurrences = await occurrencesResponse.Content.ReadFromJsonAsync<RecurringOccurrenceResponse[]>(ApiJson.Options);
        Assert.NotNull(occurrences);
        var occurrence = Assert.Single(occurrences);
        Assert.Equal(entry.Id, occurrence.RecurringEntryId);
        Assert.Equal(RecurringOccurrenceStatus.Posted, occurrence.Status);
        Assert.Equal(created.Id, occurrence.TransactionId);
    }

    [Fact]
    public async Task Fixed_income_stores_the_checking_account_on_the_entry()
    {
        var client = await fixture.RegisterClientAsync();
        var wallet = await CreateAccountAsync(client, AccountType.Wallet, "Carteira");
        var checking = await CreateAccountAsync(client, AccountType.Checking, "Corrente");
        var category = await CreateCategoryAsync(client, "Salário fixo", EntryType.Income);
        var today = DateTime.UtcNow;

        var rejected = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                wallet.Id,
                category.Id,
                "Salário",
                4000m,
                EntryType.Income,
                today,
                TransactionStatus.Completed,
                null,
                IsFixed: true,
                PostingDay: today.Day),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        await CreateFixedAsync(
            client,
            checking.Id,
            category.Id,
            "Salário",
            4000m,
            EntryType.Income,
            today,
            1);

        var entriesResponse = await client.GetAsync("/api/recurring-entries?pageSize=20");
        var entries = await entriesResponse.Content.ReadFromJsonAsync<PagedResult<RecurringEntryResponse>>(ApiJson.Options);
        Assert.NotNull(entries);
        var entry = Assert.Single(entries.Items);
        Assert.Equal(checking.Id, entry.AccountId);

        var update = await client.PutAsJsonAsync(
            $"/api/recurring-entries/{entry.Id}",
            new UpdateRecurringEntryRequest("Salário mensal", 4200m, category.Id, 1, "Ajustado", checking.Id),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var delete = await client.DeleteAsync($"/api/recurring-entries/{entry.Id}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);

        var afterDelete = await client.GetAsync("/api/recurring-entries?pageSize=20");
        var remaining = await afterDelete.Content.ReadFromJsonAsync<PagedResult<RecurringEntryResponse>>(ApiJson.Options);
        Assert.NotNull(remaining);
        Assert.Empty(remaining.Items);
    }

    [Fact]
    public async Task Pending_fixed_income_is_posted_to_the_chosen_checking_account()
    {
        var client = await fixture.RegisterClientAsync();
        var checking = await CreateAccountAsync(client, AccountType.Checking, "Corrente");
        var other = await CreateAccountAsync(client, AccountType.Checking, "Reserva");
        var category = await CreateCategoryAsync(client, "Salário mensal", EntryType.Income);
        var previousMonth = DateTime.UtcNow.AddMonths(-1);

        await CreateFixedAsync(
            client,
            checking.Id,
            category.Id,
            "Salário",
            4000m,
            EntryType.Income,
            previousMonth,
            1);

        var occurrencesResponse = await client.GetAsync("/api/recurring-entries/occurrences");
        var occurrences = await occurrencesResponse.Content.ReadFromJsonAsync<RecurringOccurrenceResponse[]>(ApiJson.Options);
        Assert.NotNull(occurrences);
        var pending = Assert.Single(occurrences, item => item.Status == RecurringOccurrenceStatus.Pending);
        Assert.Equal(EntryType.Income, pending.Type);

        var postedResponse = await client.PostAsJsonAsync(
            $"/api/recurring-entries/occurrences/{pending.Id}/post",
            new PostRecurringOccurrenceRequest(checking.Id),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.OK, postedResponse.StatusCode);
        var posted = await postedResponse.Content.ReadFromJsonAsync<RecurringOccurrenceResponse>(ApiJson.Options);
        Assert.NotNull(posted);
        Assert.Equal(RecurringOccurrenceStatus.Posted, posted.Status);
        Assert.Equal(checking.Id, posted.AccountId);

        var transactionsResponse = await client.GetAsync("/api/transactions?pageSize=20");
        var transactions = await transactionsResponse.Content.ReadFromJsonAsync<PagedResult<TransactionResponse>>(ApiJson.Options);
        Assert.NotNull(transactions);
        Assert.Contains(transactions.Items, item => item.Id == posted.TransactionId && item.AccountId == checking.Id);
        Assert.DoesNotContain(transactions.Items, item => item.Id == posted.TransactionId && item.AccountId == other.Id);
    }

    private static async Task<TransactionResponse> CreateFixedAsync(
        HttpClient client,
        Guid accountId,
        Guid categoryId,
        string description,
        decimal amount,
        EntryType type,
        DateTime date,
        int postingDay)
    {
        var response = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                accountId,
                categoryId,
                description,
                amount,
                type,
                DateTime.SpecifyKind(date, DateTimeKind.Utc),
                TransactionStatus.Completed,
                null,
                IsFixed: true,
                PostingDay: postingDay),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<TransactionResponse>(ApiJson.Options);
        return created ?? throw new InvalidOperationException("A movimentação fixa de teste não foi criada.");
    }

    private static async Task<AccountResponse> CreateAccountAsync(HttpClient client, AccountType type, string name)
    {
        var request = type == AccountType.Checking
            ? new CreateAccountRequest(name, type, 0m, "1234", $"1000-{name}")
            : new CreateAccountRequest(name, type, 0m);
        var response = await client.PostAsJsonAsync("/api/accounts", request, ApiJson.Options);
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
