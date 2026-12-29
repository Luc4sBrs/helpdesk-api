using HelpDesk.Api.Models.Enums;

namespace HelpDesk.Api.DTOs.Common;

/// <summary>
/// Identidade do usuário autenticado na requisição.
/// Na Fase 4 será preenchida a partir das claims do JWT.
/// </summary>
public record UserContext(Guid UserId, UserRole Role)
{
    public bool IsAdmin => Role == UserRole.Admin;
}
