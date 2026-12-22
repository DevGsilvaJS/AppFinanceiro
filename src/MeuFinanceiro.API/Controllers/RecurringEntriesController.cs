using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.RecurringEntries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeuFinanceiro.API.Controllers;

/// <summary>
/// Acompanhamento de receitas e despesas fixas.
/// </summary>
[Authorize]
[ApiController]
[Route("api/recurring-entries")]
public sealed class RecurringEntriesController(RecurringEntryService entries) : ControllerBase
{
    /// <summary>
    /// Lista os lançamentos fixos do cliente autenticado.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<RecurringEntryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<RecurringEntryResponse>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await entries.ListAsync(new ListRecurringEntriesQuery(page, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Lista os lançamentos fixos do mês, gerando os que ainda faltam.
    /// </summary>
    [HttpGet("occurrences")]
    [ProducesResponseType(typeof(IReadOnlyList<RecurringOccurrenceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<RecurringOccurrenceResponse>>> ListOccurrences(
        [FromQuery] int? year,
        [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var result = await entries.ListOccurrencesAsync(
            new ListRecurringOccurrencesQuery(year, month),
            cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Consulta um lançamento fixo.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(RecurringEntryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecurringEntryResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var entry = await entries.GetAsync(id, cancellationToken);
        return Ok(entry);
    }

    /// <summary>
    /// Atualiza um lançamento fixo.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(RecurringEntryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecurringEntryResponse>> Update(
        Guid id,
        UpdateRecurringEntryRequest request,
        CancellationToken cancellationToken)
    {
        var entry = await entries.UpdateAsync(id, request, cancellationToken);
        return Ok(entry);
    }

    /// <summary>
    /// Exclui um lançamento fixo. As movimentações já lançadas permanecem.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await entries.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Confirma a receita fixa do mês na conta corrente escolhida.
    /// </summary>
    [HttpPost("occurrences/{id:guid}/post")]
    [ProducesResponseType(typeof(RecurringOccurrenceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RecurringOccurrenceResponse>> PostOccurrence(
        Guid id,
        PostRecurringOccurrenceRequest request,
        CancellationToken cancellationToken)
    {
        var occurrence = await entries.PostAsync(id, request, cancellationToken);
        return Ok(occurrence);
    }
}
