using System.Net;
using System.Net.Http.Json;
using MeuFinanceiro.API.Contracts;
using MeuFinanceiro.Infrastructure.Persistence;
using MeuFinanceiro.IntegrationTests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MeuFinanceiro.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
public sealed class HealthEndpointTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Get_returns_healthy_when_the_database_is_available()
    {
        var response = await fixture.Client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>(ApiJson.Options);
        Assert.NotNull(body);
        Assert.Equal("Healthy", body.Status);
        Assert.Equal("Connected", body.Database);
        Assert.Equal(DateTimeKind.Utc, body.Timestamp.Kind);
    }

    [Fact]
    public async Task The_application_uses_the_dedicated_test_database()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<MeuFinanceiroDbContext>();
        var connectionString = context.Database.GetConnectionString();
        Assert.NotNull(connectionString);

        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        Assert.Equal(TestDatabase.Name, builder.Database);
    }
}
