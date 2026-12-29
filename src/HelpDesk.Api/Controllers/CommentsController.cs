using HelpDesk.Api.DTOs.Comments;
using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Api.Controllers;

[ApiController]
[Route("api/tickets/{ticketId:guid}/comments")]
[Authorize]
[Produces("application/json")]
public class CommentsController(ICommentService commentService, IUserContextResolver userContextResolver) : ControllerBase
{
    /// <summary>Lista os comentários de um chamado.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CommentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByTicket(Guid ticketId, CancellationToken cancellationToken)
    {
        var comments = await commentService.GetByTicketAsync(ticketId, CurrentUser(), cancellationToken);
        return Ok(comments);
    }

    /// <summary>Adiciona um comentário ao chamado (autor = usuário autenticado).</summary>
    [HttpPost]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        Guid ticketId,
        [FromBody] CommentCreateRequest request,
        CancellationToken cancellationToken)
    {
        var comment = await commentService.CreateAsync(ticketId, request, CurrentUser(), cancellationToken);
        return CreatedAtAction(nameof(GetByTicket), new { ticketId }, comment);
    }

    private UserContext CurrentUser() =>
        userContextResolver.Resolve() ?? throw new UnauthorizedException();
}
