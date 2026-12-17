using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.Transactions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeuFinanceiro.API.Controllers;

/// <summary>
/// Consulta e cadastro de movimentações financeiras.
/// </summary>
[Authorize]
[ApiController]
[Route("api/transactions")]
public sealed class TransactionsController(TransactionService transactions) : ControllerBase
{
    /// <summary>
    /// Lista as movimentações do cliente autenticado.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TransactionResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<TransactionResponse>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await transactions.ListAsync(new ListTransactionsQuery(page, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Cadastra uma movimentação.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(TransactionResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TransactionResponse>> Create(
        CreateTransactionRequest request,
        CancellationToken cancellationToken)
    {
        var transaction = await transactions.CreateAsync(request, cancellationToken);
        return Created($"/api/transactions/{transaction.Id}", transaction);
    }
}
