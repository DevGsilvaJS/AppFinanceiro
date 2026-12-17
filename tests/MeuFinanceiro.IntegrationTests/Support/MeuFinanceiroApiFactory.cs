using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace MeuFinanceiro.IntegrationTests.Support;

public sealed class MeuFinanceiroApiFactory : WebApplicationFactory<Program>
{
    private readonly string _connectionString;

    public MeuFinanceiroApiFactory(string connectionString)
    {
        _connectionString = connectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _connectionString,
                ["Database:SeedDemoData"] = "false",
                ["Auth:Issuer"] = "MeuFinanceiro",
                ["Auth:Audience"] = "MeuFinanceiro.Mobile",
                ["Auth:SigningKey"] = "testing-only-meufinanceiro-signing-key",
                ["Auth:AccessTokenMinutes"] = "60"
            });
        });
    }
}
