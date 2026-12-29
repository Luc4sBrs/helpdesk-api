namespace HelpDesk.Api.Interfaces;

/// <summary>
/// Garante que o usuário identificado no token JWT continua ativo.
/// </summary>
public interface IUserStatusGuard
{
    Task EnsureActiveAsync(Guid userId, CancellationToken cancellationToken = default);
}
