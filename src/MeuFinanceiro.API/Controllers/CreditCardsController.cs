using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.CreditCards;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeuFinanceiro.API.Controllers;

/// <summary>
/// Consulta e cadastro de cartões de crédito.
/// </summary>
[Authorize]
[ApiController]
[Route("api/credit-cards")]
public sealed class CreditCardsController(CreditCardService cards) : ControllerBase
{
    /// <summary>
    /// Lista os cartões do cliente autenticado.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CreditCardResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<CreditCardResponse>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await cards.ListAsync(new ListCreditCardsQuery(page, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Cadastra um cartão de crédito.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(CreditCardResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreditCardResponse>> Create(
        CreateCreditCardRequest request,
        CancellationToken cancellationToken)
    {
        var card = await cards.CreateAsync(request, cancellationToken);
        return Created($"/api/credit-cards/{card.Id}", card);
    }
}
