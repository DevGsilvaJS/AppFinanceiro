using System.Text.Json.Serialization;
using MeuFinanceiro.API.Authentication;
using MeuFinanceiro.API.Configuration;
using MeuFinanceiro.API.Middleware;
using MeuFinanceiro.Application;
using MeuFinanceiro.Infrastructure;
using MeuFinanceiro.Infrastructure.Persistence;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    });
}

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    });

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddMeuFinanceiroAuth(builder.Configuration);
builder.Services.AddMobileCors(builder.Configuration);
builder.Services.AddMeuFinanceiroSwagger();

var app = builder.Build();

if (!app.Environment.IsEnvironment("Testing"))
    app.UseForwardedHeaders();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MeuFinanceiro API v1");
        options.RoutePrefix = "swagger";
    });
}

if (!app.Environment.IsEnvironment("Testing"))
    app.UseHttpsRedirection();

app.UseCors(CorsConfiguration.PolicyName);
app.UseMeuFinanceiroAuth();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment() && app.Configuration.GetValue<bool>("Database:SeedDemoData"))
    await DemoDataSeeder.SeedAsync(app.Services, app.Logger);

if (app.Configuration.GetValue<bool>("Database:ApplyMigrationsOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var database = scope.ServiceProvider.GetRequiredService<MeuFinanceiroDbContext>();
    await database.Database.MigrateAsync();
}

app.Run();

public partial class Program;
