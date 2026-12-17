using MeuFinanceiro.Application.Common.Models;
using MeuFinanceiro.Application.Features.FamilyMembers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MeuFinanceiro.API.Controllers;

/// <summary>
/// Perfis de familiares criados dentro da conta do cliente autenticado.
/// </summary>
[Authorize]
[ApiController]
[Route("api/family-members")]
public sealed class FamilyMembersController(FamilyMemberService members) : ControllerBase
{
    /// <summary>
    /// Lista os familiares da conta autenticada.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<FamilyMemberResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PagedResult<FamilyMemberResponse>>> List(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await members.ListAsync(new ListFamilyMembersQuery(page, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Consulta um familiar da conta autenticada.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(FamilyMemberResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FamilyMemberResponse>> Get(Guid id, CancellationToken cancellationToken)
    {
        var member = await members.GetAsync(id, cancellationToken);
        return Ok(member);
    }

    /// <summary>
    /// Cadastra o perfil de um familiar nesta conta.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(FamilyMemberResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FamilyMemberResponse>> Create(
        CreateFamilyMemberRequest request,
        CancellationToken cancellationToken)
    {
        var member = await members.CreateAsync(request, cancellationToken);
        return Created($"/api/family-members/{member.Id}", member);
    }

    /// <summary>
    /// Atualiza o perfil de um familiar.
    /// </summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(FamilyMemberResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FamilyMemberResponse>> Update(
        Guid id,
        UpdateFamilyMemberRequest request,
        CancellationToken cancellationToken)
    {
        var member = await members.UpdateAsync(id, request, cancellationToken);
        return Ok(member);
    }

    /// <summary>
    /// Exclui o perfil de um familiar.
    /// </summary>
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await members.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
