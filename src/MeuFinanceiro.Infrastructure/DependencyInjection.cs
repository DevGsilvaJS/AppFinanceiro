using MeuFinanceiro.Application.Abstractions;
using MeuFinanceiro.Application.Abstractions.Persistence;
using MeuFinanceiro.Infrastructure.Persistence;
using MeuFinanceiro.Infrastructure.Persistence.Repositories;
using MeuFinanceiro.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MeuFinanceiro.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddDbContext<MeuFinanceiroDbContext>((serviceProvider, options) =>
        {
            var configuration = serviceProvider.GetRequiredService<IConfiguration>();
            NpgsqlOptions.Configure(options, ConnectionStringFactory.Resolve(configuration));
        });

        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();
        services.AddScoped<ICreditCardRepository, CreditCardRepository>();
        services.AddScoped<IThirdPartyRepository, ThirdPartyRepository>();
        services.AddScoped<IThirdPartyReceivableRepository, ThirdPartyReceivableRepository>();
        services.AddScoped<IFamilyMemberRepository, FamilyMemberRepository>();
        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IRecurringEntryRepository, RecurringEntryRepository>();
        services.AddScoped<IDatabaseHealthCheck, DatabaseHealthCheck>();
        return services;
    }
}
