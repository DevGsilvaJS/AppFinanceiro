using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.ThirdParties;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeuFinanceiro.API.Controllers;

/// <summary>
/// Cadastro das pessoas que usam o cartão do cliente.
/// </summary>
[Authorize]
[ApiController]
[Route("api/third-parties")]
public sealed class ThirdPartiesController(ThirdPartyService parties) : ControllerBase
{
    /// <summary>
    /// Lista os terceiros do cliente autenticado.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ThirdPartyResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<ThirdPartyResponse>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await parties.ListAsync(new ListThirdPartiesQuery(page, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Consulta um terceiro do cliente autenticado.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ThirdPartyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ThirdPartyResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var party = await parties.GetAsync(id, cancellationToken);
        return Ok(party);
    }

    /// <summary>
    /// Cadastra um terceiro.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ThirdPartyResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ThirdPartyResponse>> Create(
        CreateThirdPartyRequest request,
        CancellationToken cancellationToken)
    {
        var party = await parties.CreateAsync(request, cancellationToken);
        return Created($"/api/third-parties/{party.Id}", party);
    }

    /// <summary>
    /// Atualiza o nome de um terceiro.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(ThirdPartyResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ThirdPartyResponse>> Update(
        Guid id,
        UpdateThirdPartyRequest request,
        CancellationToken cancellationToken)
    {
        var party = await parties.UpdateAsync(id, request, cancellationToken);
        return Ok(party);
    }

    /// <summary>
    /// Exclui um terceiro sem despesas vinculadas.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await parties.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
