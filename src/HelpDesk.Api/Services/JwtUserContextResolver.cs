using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.Interfaces;
using HelpDesk.Api.Models.Enums;

namespace HelpDesk.Api.Services;

public class JwtUserContextResolver(IHttpContextAccessor accessor) : IUserContextResolver
{
    public UserContext? Resolve()
    {
        var principal = accessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true)
            return null;

        var idValue = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (!Guid.TryParse(idValue, out var userId))
            return null;

        var roleValue = principal.FindFirstValue(ClaimTypes.Role) ?? principal.FindFirstValue("role");
        var role = Enum.TryParse<UserRole>(roleValue, ignoreCase: true, out var parsed)
            ? parsed
            : UserRole.User;

        return new UserContext(userId, role);
    }
}
