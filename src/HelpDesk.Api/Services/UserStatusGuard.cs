using HelpDesk.Api.Data;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Services;

public class UserStatusGuard(HelpDeskDbContext context) : IUserStatusGuard
{
    public async Task EnsureActiveAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var isActive = await context.Users
            .AsNoTracking()
            .AnyAsync(u => u.Id == userId && u.IsActive, cancellationToken);

        if (!isActive)
            throw new UnauthorizedException("Usuário inativo ou não encontrado.");
    }
}
