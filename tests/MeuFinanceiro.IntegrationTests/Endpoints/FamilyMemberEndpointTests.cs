using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.Accounts;
using MeuFinanceiro.Application.Features.Auth;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Application.Features.FamilyMembers;
using MeuFinanceiro.Application.Features.Transactions;
using MeuFinanceiro.Domain.Enums;
using MeuFinanceiro.Infrastructure.Persistence;
using MeuFinanceiro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class FamilyMemberEndpointTests(PostgresFixture fixture)
{
    private const string Password = "Senha#Forte1";

    [Fact]
    public async Task Owner_creates_a_profile_and_another_customer_cannot_see_it()
    {
        var owner = await fixture.RegisterClientAsync();
        var created = await CreateMemberAsync(owner, "Maria Silva", "maria.silva");
        var other = await fixture.RegisterClientAsync();

        var list = await owner.GetAsync("/api/family-members?pageSize=20");
        var raw = await list.Content.ReadAsStringAsync();
        Assert.True(list.IsSuccessStatusCode, raw);
        var page = System.Text.Json.JsonSerializer.Deserialize<PagedResult<FamilyMemberResponse>>(raw, ApiJson.Options);
        Assert.NotNull(page);
        Assert.Contains(page.Items, item => item.Id == created.Id && item.Email == created.Email);

        var hidden = await other.GetAsync($"/api/family-members/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
    }

    [Fact]
    public async Task Family_member_signs_in_to_the_same_account()
    {
        var owner = await fixture.RegisterClientAsync();
        var accountResponse = await owner.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Conta da família", AccountType.Checking, 10m, "1234", "56789-0"),
            ApiJson.Options);
        accountResponse.EnsureSuccessStatusCode();
        var account = await accountResponse.Content.ReadFromJsonAsync<AccountResponse>(ApiJson.Options);

        var member = await CreateMemberAsync(owner, "Maria Silva", "maria.acesso");
        var login = fixture.Factory.CreateClient();
        var signedIn = await login.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(member.Email, Password),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.OK, signedIn.StatusCode);
        var auth = await signedIn.Content.ReadFromJsonAsync<AuthResponse>(ApiJson.Options);
        Assert.NotNull(auth);
        Assert.Equal("Maria Silva", auth.User.Name);
        Assert.Equal(member.Email, auth.User.Email);

        login.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        var accounts = await login.GetFromJsonAsync<PagedResult<AccountResponse>>("/api/accounts?pageSize=20", ApiJson.Options);
        Assert.NotNull(accounts);
        Assert.Contains(accounts.Items, item => item.Id == account!.Id);
    }

    [Fact]
    public async Task Weak_or_mismatched_password_is_rejected()
    {
        var owner = await fixture.RegisterClientAsync();
        var weak = await owner.PostAsJsonAsync(
            "/api/family-members",
            new CreateFamilyMemberRequest("Maria Silva", UniqueEmail("fraca"), "senhafraca", "senhafraca", Relationship.Mother),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        Assert.Contains("maiúscula", await weak.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        var mismatch = await owner.PostAsJsonAsync(
            "/api/family-members",
            new CreateFamilyMemberRequest("Maria Silva", UniqueEmail("confirma"), Password, "Outra#Senha1", Relationship.Mother),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.BadRequest, mismatch.StatusCode);
        Assert.Contains("não confere", await mismatch.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Email_already_used_by_an_account_cannot_be_reused()
    {
        var takenEmail = UniqueEmail("titular");
        await fixture.RegisterClientAsync(email: takenEmail);
        var registered = await fixture.RegisterClientAsync();
        var taken = await registered.PostAsJsonAsync(
            "/api/family-members",
            new CreateFamilyMemberRequest("Maria Silva", takenEmail, Password, Password, Relationship.Mother),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);

        var member = await CreateMemberAsync(registered, "João Souza", "joao.acesso");
        var signup = fixture.Factory.CreateClient();
        var blocked = await signup.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Outra Pessoa", member.Email, Password, Password),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
    }

    [Fact]
    public async Task Duplicate_name_is_rejected_and_the_profile_can_be_edited_and_deleted()
    {
        var client = await fixture.RegisterClientAsync();
        var member = await CreateMemberAsync(client, "Maria", "maria.editar");

        var duplicate = await client.PostAsJsonAsync(
            "/api/family-members",
            new CreateFamilyMemberRequest("maria", UniqueEmail("duplicada"), Password, Password, Relationship.Child),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        var updated = await client.PutAsJsonAsync(
            $"/api/family-members/{member.Id}",
            new UpdateFamilyMemberRequest("Maria Clara", UniqueEmail("nova"), Relationship.Child),
            ApiJson.Options);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var body = await updated.Content.ReadFromJsonAsync<FamilyMemberResponse>(ApiJson.Options);
        Assert.NotNull(body);
        Assert.Equal("Maria Clara", body.Name);
        Assert.Equal(Relationship.Child, body.Relationship);
        Assert.DoesNotContain("password", await updated.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        var removed = await client.DeleteAsync($"/api/family-members/{member.Id}");
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
    }

    [Fact]
    public async Task Expense_keeps_the_name_of_the_person_who_launched_it()
    {
        var owner = await fixture.RegisterClientAsync(fullName: "Gabriel Silva");
        var accountResponse = await owner.PostAsJsonAsync(
            "/api/accounts",
            new CreateAccountRequest("Conta da família", AccountType.Checking, 0m, "1234", "56789-0"),
            ApiJson.Options);
        accountResponse.EnsureSuccessStatusCode();
        var account = await accountResponse.Content.ReadFromJsonAsync<AccountResponse>(ApiJson.Options);
        Assert.NotNull(account);

        var categoryResponse = await owner.PostAsJsonAsync(
            "/api/categories",
            new CreateCategoryRequest("Mercado", EntryType.Expense, "#336699", "tag"),
            ApiJson.Options);
        categoryResponse.EnsureSuccessStatusCode();
        var category = await categoryResponse.Content.ReadFromJsonAsync<CategoryResponse>(ApiJson.Options);
        Assert.NotNull(category);

        var ownerExpense = await PostExpenseAsync(owner, account.Id, category.Id, "Aluguel");
        Assert.Equal("Gabriel Silva", ownerExpense.CreatedByName);
        Assert.Equal(account.UserId, ownerExpense.CreatedByUserId);

        var member = await CreateMemberAsync(owner, "Ana Clara Souza", "ana.lanca");
        var login = fixture.Factory.CreateClient();
        var signedIn = await login.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(member.Email, Password),
            ApiJson.Options);
        signedIn.EnsureSuccessStatusCode();
        var auth = await signedIn.Content.ReadFromJsonAsync<AuthResponse>(ApiJson.Options);
        Assert.NotNull(auth);
        login.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

        var familyExpense = await PostExpenseAsync(login, account.Id, category.Id, "Padaria");
        Assert.Equal("Ana Clara Souza", familyExpense.CreatedByName);
        Assert.Equal(account.UserId, familyExpense.UserId);
        Assert.NotEqual(account.UserId, familyExpense.CreatedByUserId);

        await using (var scope = fixture.Factory.Services.CreateAsyncScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<MeuFinanceiroDbContext>();
            var person = await context.Users.SingleAsync(user => user.Email == member.Email);
            Assert.Equal(person.Id, familyExpense.CreatedByUserId);
        }

        var list = await owner.GetFromJsonAsync<PagedResult<TransactionResponse>>("/api/transactions?pageSize=20", ApiJson.Options);
        Assert.NotNull(list);
        Assert.Contains(list.Items, item => item.Id == ownerExpense.Id && item.CreatedByName == "Gabriel Silva");
        Assert.Contains(list.Items, item => item.Id == familyExpense.Id && item.CreatedByName == "Ana Clara Souza");

        var removed = await owner.DeleteAsync($"/api/family-members/{member.Id}");
        Assert.Equal(HttpStatusCode.Conflict, removed.StatusCode);
        Assert.Contains("lançou", await removed.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    private static async Task<TransactionResponse> PostExpenseAsync(
        HttpClient client,
        Guid accountId,
        Guid categoryId,
        string description)
    {
        var response = await client.PostAsJsonAsync(
            "/api/transactions",
            new CreateTransactionRequest(
                accountId,
                categoryId,
                description,
                12.50m,
                EntryType.Expense,
                new DateTime(2026, 12, 17, 12, 0, 0, DateTimeKind.Utc),
                TransactionStatus.Completed,
                null),
            ApiJson.Options);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.True(response.IsSuccessStatusCode, raw);
        return System.Text.Json.JsonSerializer.Deserialize<TransactionResponse>(raw, ApiJson.Options)
            ?? throw new InvalidOperationException("A despesa de teste não foi criada.");
    }

    private static async Task<FamilyMemberResponse> CreateMemberAsync(HttpClient client, string name, string emailPrefix)
    {
        var response = await client.PostAsJsonAsync(
            "/api/family-members",
            new CreateFamilyMemberRequest(name, UniqueEmail(emailPrefix), Password, Password, Relationship.Mother),
            ApiJson.Options);
        response.EnsureSuccessStatusCode();
        var member = await response.Content.ReadFromJsonAsync<FamilyMemberResponse>(ApiJson.Options);
        return member ?? throw new InvalidOperationException("O familiar de teste não foi criado.");
    }

    private static string UniqueEmail(string prefix) => $"{prefix}.{Guid.NewGuid():N}@example.com";
}
