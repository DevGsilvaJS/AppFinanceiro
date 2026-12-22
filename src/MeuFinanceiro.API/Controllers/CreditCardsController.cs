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
public sealed class CreditCardsController(
    CreditCardService cards,
    CreditCardStatementService statements) : ControllerBase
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

    /// <summary>
    /// Atualiza um cartão de crédito.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(CreditCardResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreditCardResponse>> Update(
        Guid id,
        UpdateCreditCardRequest request,
        CancellationToken cancellationToken)
    {
        var card = await cards.UpdateAsync(id, request, cancellationToken);
        return Ok(card);
    }

    /// <summary>
    /// Exclui um cartão sem despesas vinculadas.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await cards.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Demonstrativo do cartão com despesas pessoais e de terceiros.
    /// </summary>
    [HttpGet("{id:guid}/statement")]
    [ProducesResponseType(typeof(CreditCardStatementResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CreditCardStatementResponse>> Statement(
        Guid id,
        [FromQuery] int year,
        [FromQuery] int month,
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow;
        var statement = await statements.GetAsync(
            id,
            new GetCreditCardStatementQuery(year == 0 ? today.Year : year, month == 0 ? today.Month : month),
            cancellationToken);
        return Ok(statement);
    }
}
