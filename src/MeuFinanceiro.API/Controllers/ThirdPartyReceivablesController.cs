using MeuFinanceiro.Application.Features.ThirdPartyReceivables;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeuFinanceiro.API.Controllers;

[Authorize]
[ApiController]
[Route("api/third-party-receivables")]
public sealed class ThirdPartyReceivablesController(ThirdPartyReceivableService receivables) : ControllerBase
{
    [HttpPost("{id:guid}/receive")]
    [ProducesResponseType(typeof(ThirdPartyReceivableResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ThirdPartyReceivableResponse>> Receive(
        Guid id,
        ReceiveThirdPartyReceivableRequest request,
        CancellationToken cancellationToken)
    {
        var result = await receivables.ReceiveAsync(id, request, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id:guid}/reactivate")]
    [ProducesResponseType(typeof(ThirdPartyReceivableResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ThirdPartyReceivableResponse>> Reactivate(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await receivables.ReactivateAsync(id, cancellationToken);
        return Ok(result);
    }
}