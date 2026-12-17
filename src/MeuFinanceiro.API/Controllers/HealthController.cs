using MeuFinanceiro.API.Contracts;
using MeuFinanceiro.Application.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace MeuFinanceiro.API.Controllers;

/// <summary>
/// Verifica se a API e o banco de dados estão disponíveis.
/// </summary>
[ApiController]
[Route("api/health")]
public sealed class HealthController(IDatabaseHealthCheck database) : ControllerBase
{
    /// <summary>
    /// Retorna o status da API e a conectividade com o PostgreSQL.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
    {
        var health = await database.CheckAsync(cancellationToken);
        var databaseStatus = health switch
        {
            { IsConnected: false } => "Unavailable",
            { HasPendingMigrations: true } => "PendingMigrations",
            _ => "Connected"
        };

        var isHealthy = health.IsConnected && !health.HasPendingMigrations;
        var response = new HealthResponse(
            isHealthy ? "Healthy" : "Unhealthy",
            databaseStatus,
            DateTime.UtcNow);

        return isHealthy
            ? Ok(response)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
    }
}
