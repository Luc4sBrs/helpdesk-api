using HelpDesk.Api.Data;
using HelpDesk.Api.DTOs.Comments;
using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Interfaces;
using HelpDesk.Api.Models;
using HelpDesk.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Services;

public class CommentService(
    HelpDeskDbContext context,
    IUserStatusGuard userStatusGuard) : ICommentService
{
    public async Task<IReadOnlyList<CommentResponse>> GetByTicketAsync(
        Guid ticketId,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);
        await FindAccessibleTicketAsync(ticketId, user, cancellationToken);

        return await ProjectComments()
            .Where(c => c.TicketId == ticketId)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<CommentResponse> CreateAsync(
        Guid ticketId,
        CommentCreateRequest request,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);

        if (string.IsNullOrWhiteSpace(request.Content))
            throw new ValidationException("O conteúdo do comentário é obrigatório.");

        var ticket = await FindAccessibleTicketAsync(ticketId, user, cancellationToken);

        if (ticket.Status == TicketStatus.Closed)
            throw new ConflictException("Chamados encerrados não podem receber comentários.");

        var comment = new Comment
        {
            Content = request.Content.Trim(),
            CreatedAt = DateTime.UtcNow,
            TicketId = ticketId,
            UserId = user.UserId
        };

        context.Comments.Add(comment);
        await context.SaveChangesAsync(cancellationToken);

        return await ProjectComments()
            .FirstAsync(c => c.Id == comment.Id, cancellationToken);
    }

    private async Task<Ticket> FindAccessibleTicketAsync(
        Guid ticketId,
        UserContext user,
        CancellationToken cancellationToken)
    {
        var ticket = await context.Tickets.FindAsync([ticketId], cancellationToken)
            ?? throw new NotFoundException($"Chamado {ticketId} não encontrado.");

        if (!user.IsAdmin && ticket.UserId != user.UserId)
            throw new ForbiddenException("Você não tem permissão para acessar este chamado.");

        return ticket;
    }

    private IQueryable<CommentResponse> ProjectComments()
    {
        return context.Comments.AsNoTracking().Select(c => new CommentResponse
        {
            Id = c.Id,
            Content = c.Content,
            CreatedAt = c.CreatedAt,
            TicketId = c.TicketId,
            UserId = c.UserId,
            UserName = c.User.Name,
            UserRole = c.User.Role
        });
    }
}
