using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.DTOs.Users;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
[Produces("application/json")]
public class UsersController(IUserService userService, IUserContextResolver userContextResolver) : ControllerBase
{
    /// <summary>Lista todos os usuários (somente Admin).</summary>
    [Authorize(Roles = "Admin")]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<UserResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var users = await userService.GetAllAsync(CurrentUser(), cancellationToken);
        return Ok(users);
    }

    /// <summary>Consulta um usuário por ID (Admin ou o próprio usuário).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await userService.GetByIdAsync(id, CurrentUser(), cancellationToken);
        return Ok(user);
    }

    /// <summary>Atualiza dados do usuário (Admin ou o próprio usuário).</summary>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UserUpdateRequest request,
        CancellationToken cancellationToken)
    {
        var user = await userService.UpdateAsync(id, request, CurrentUser(), cancellationToken);
        return Ok(user);
    }

    /// <summary>Desativa um usuário (somente Admin).</summary>
    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:guid}/deactivate")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Deactivate(Guid id, CancellationToken cancellationToken)
    {
        await userService.DeactivateAsync(id, CurrentUser(), cancellationToken);
        return NoContent();
    }

    private UserContext CurrentUser() =>
        userContextResolver.Resolve() ?? throw new UnauthorizedException();
}
