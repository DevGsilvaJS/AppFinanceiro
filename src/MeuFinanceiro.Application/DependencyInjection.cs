using FluentValidation;
using MeuFinanceiro.Application.Common.Validation;
using MeuFinanceiro.Application.Features.Accounts;
using MeuFinanceiro.Application.Features.Auth;
using MeuFinanceiro.Application.Features.Categories;
using MeuFinanceiro.Application.Features.CreditCards;
using MeuFinanceiro.Application.Features.FamilyMembers;
using MeuFinanceiro.Application.Features.ThirdParties;
using MeuFinanceiro.Application.Features.Transactions;
using Microsoft.Extensions.DependencyInjection;

namespace MeuFinanceiro.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ValidationSetup.Configure();
        services.AddValidatorsFromAssemblyContaining<AccountService>();
        services.AddScoped<AuthService>();
        services.AddScoped<AccountService>();
        services.AddScoped<CategoryService>();
        services.AddScoped<CreditCardService>();
        services.AddScoped<ThirdPartyService>();
        services.AddScoped<FamilyMemberService>();
        services.AddScoped<TransactionService>();
        return services;
    }
}
