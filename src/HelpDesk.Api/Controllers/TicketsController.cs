using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.DTOs.Tickets;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Api.Controllers;

[ApiController]
[Route("api/tickets")]
[Authorize]
[Produces("application/json")]
public class TicketsController(ITicketService ticketService, IUserContextResolver userContextResolver) : ControllerBase
{
    /// <summary>Lista chamados com filtros opcionais.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<TicketResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] TicketFilterQuery filter, CancellationToken cancellationToken)
    {
        var tickets = await ticketService.GetAllAsync(filter, CurrentUser(), cancellationToken);
        return Ok(tickets);
    }

    /// <summary>Consulta a quantidade de chamados com status Open.</summary>
    [HttpGet("open-count")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOpenCount(CancellationToken cancellationToken)
    {
        var count = await ticketService.GetOpenCountAsync(CurrentUser(), cancellationToken);
        return Ok(count);
    }

    /// <summary>Consulta um chamado por ID.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var ticket = await ticketService.GetByIdAsync(id, CurrentUser(), cancellationToken);
        return Ok(ticket);
    }

    /// <summary>Cria um novo chamado.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] TicketCreateRequest request, CancellationToken cancellationToken)
    {
        var ticket = await ticketService.CreateAsync(request, CurrentUser(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = ticket.Id }, ticket);
    }

    /// <summary>Atualiza título, descrição e prioridade de um chamado.</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] TicketUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await ticketService.UpdateAsync(id, request, CurrentUser(), cancellationToken);
        return Ok(ticket);
    }

    /// <summary>Altera o status de um chamado.</summary>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] TicketStatusUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await ticketService.UpdateStatusAsync(id, request, CurrentUser(), cancellationToken);
        return Ok(ticket);
    }

    /// <summary>Arquiva um chamado (status Closed).</summary>
    [HttpPatch("{id:guid}/archive")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken cancellationToken)
    {
        var ticket = await ticketService.ArchiveAsync(id, CurrentUser(), cancellationToken);
        return Ok(ticket);
    }

    /// <summary>Exclui um chamado (somente administradores).</summary>
    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await ticketService.DeleteAsync(id, CurrentUser(), cancellationToken);
        return NoContent();
    }

    private UserContext CurrentUser() =>
        userContextResolver.Resolve() ?? throw new UnauthorizedException();
}
