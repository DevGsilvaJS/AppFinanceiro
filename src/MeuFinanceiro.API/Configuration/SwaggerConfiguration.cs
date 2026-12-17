using System.Reflection;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace MeuFinanceiro.API.Configuration;

public static class SwaggerConfiguration
{
    public static IServiceCollection AddMeuFinanceiroSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "MeuFinanceiro API",
                Version = "v1",
                Description = "API do MeuFinanceiro para contas, categorias e movimentações."
            });

            options.SchemaFilter<EnumSchemaFilter>();

            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
                options.IncludeXmlComments(xmlPath);
        });

        return services;
    }
}
