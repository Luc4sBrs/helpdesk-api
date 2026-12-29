using HelpDesk.Api.DTOs.Auth;
using HelpDesk.Api.Models;

namespace HelpDesk.Api.Interfaces;

public interface ITokenService
{
    LoginResponse GenerateLoginResponse(User user);
}
