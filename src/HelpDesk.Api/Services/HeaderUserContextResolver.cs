using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.Interfaces;
using HelpDesk.Api.Models.Enums;

namespace HelpDesk.Api.Services;

/// <summary>
/// Resolve o contexto do usuário via headers (X-User-Id, X-User-Role) enquanto a
/// autenticação JWT não é implementada. Será substituído na Fase 4.
/// </summary>
public class HeaderUserContextResolver(IHttpContextAccessor accessor) : IUserContextResolver
{
    public UserContext? Resolve()
    {
        var headers = accessor.HttpContext?.Request.Headers;
        if (headers is null)
            return null;

        if (!Guid.TryParse(headers["X-User-Id"].FirstOrDefault(), out var userId))
            return null;

        var roleValue = headers["X-User-Role"].FirstOrDefault();
        var role = Enum.TryParse<UserRole>(roleValue, ignoreCase: true, out var parsed)
            ? parsed
            : UserRole.User;

        return new UserContext(userId, role);
    }
}
