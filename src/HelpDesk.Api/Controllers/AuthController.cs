using HelpDesk.Api.DTOs.Auth;
using HelpDesk.Api.DTOs.Users;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HelpDesk.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public class AuthController(IUserService userService, IUserContextResolver userContextResolver) : ControllerBase
{
    /// <summary>Cadastra um novo usuário (perfil User por padrão).</summary>
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register(
        [FromBody] UserRegisterRequest request,
        CancellationToken cancellationToken)
    {
        var currentUser = userContextResolver.Resolve();
        var user = await userService.RegisterAsync(request, currentUser, cancellationToken);
        return CreatedAtAction(nameof(UsersController.GetById), "Users", new { id = user.Id }, user);
    }

    /// <summary>Autentica um usuário e retorna um token JWT.</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(
        [FromBody] UserLoginRequest request,
        CancellationToken cancellationToken)
    {
        var response = await userService.LoginAsync(request, cancellationToken);
        return Ok(response);
    }
}
