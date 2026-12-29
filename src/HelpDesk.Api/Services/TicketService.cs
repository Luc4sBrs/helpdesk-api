using HelpDesk.Api.Data;
using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.DTOs.Tickets;
using HelpDesk.Api.Exceptions;
using HelpDesk.Api.Interfaces;
using HelpDesk.Api.Models;
using HelpDesk.Api.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Api.Services;

public class TicketService(
    HelpDeskDbContext context,
    IUserStatusGuard userStatusGuard) : ITicketService
{
    public async Task<IReadOnlyList<TicketResponse>> GetAllAsync(
        TicketFilterQuery filter,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);

        var query = ScopedTickets(user);

        if (filter.Priority.HasValue)
            query = query.Where(t => t.Priority == filter.Priority.Value);

        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);

        if (user.IsAdmin && filter.UserId.HasValue)
            query = query.Where(t => t.UserId == filter.UserId.Value);

        if (filter.HighPriorityOnly)
            query = query.Where(t => t.Priority == TicketPriority.High);

        if (filter.FromDate.HasValue)
            query = query.Where(t => t.CreatedAt >= filter.FromDate.Value.ToUniversalTime());

        if (filter.ToDate.HasValue)
            query = query.Where(t => t.CreatedAt <= filter.ToDate.Value.ToUniversalTime());

        var ordered = query
            .OrderByDescending(t => t.Priority == TicketPriority.High)
            .ThenByDescending(t => t.CreatedAt);

        return await ProjectToResponse(ordered).ToListAsync(cancellationToken);
    }

    public async Task<TicketResponse> GetByIdAsync(
        Guid id,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);

        var ticket = await ProjectToResponse(ScopedTickets(user))
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

        if (ticket is null)
        {
            var exists = await context.Tickets.AnyAsync(t => t.Id == id, cancellationToken);
            if (exists)
                throw new ForbiddenException("Você não tem permissão para visualizar este chamado.");

            throw new NotFoundException($"Chamado {id} não encontrado.");
        }

        return ticket;
    }

    public async Task<TicketResponse> CreateAsync(
        TicketCreateRequest request,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);
        ValidateTicketFields(request.Title, request.Description, request.Priority);

        var ownerId = user.IsAdmin && request.UserId.HasValue
            ? request.UserId.Value
            : user.UserId;

        if (!await context.Users.AnyAsync(u => u.Id == ownerId, cancellationToken))
            throw new NotFoundException($"Usuário {ownerId} não encontrado.");

        var ticket = new Ticket
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            Priority = request.Priority,
            Status = TicketStatus.Open,
            UserId = ownerId,
            CreatedAt = DateTime.UtcNow
        };

        context.Tickets.Add(ticket);
        await context.SaveChangesAsync(cancellationToken);

        return await GetResponseByIdAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketResponse> UpdateAsync(
        Guid id,
        TicketUpdateRequest request,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);
        ValidateTicketFields(request.Title, request.Description, request.Priority);

        var ticket = await FindTrackedAsync(id, user, cancellationToken);

        ticket.Title = request.Title.Trim();
        ticket.Description = request.Description.Trim();
        ticket.Priority = request.Priority;

        await context.SaveChangesAsync(cancellationToken);

        return await GetResponseByIdAsync(id, cancellationToken);
    }

    public async Task<TicketResponse> UpdateStatusAsync(
        Guid id,
        TicketStatusUpdateRequest request,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);

        if (!Enum.IsDefined(request.Status))
            throw new ValidationException("Status inválido. Valores: Open, InProgress, Resolved, Closed.");

        var ticket = await FindTrackedAsync(id, user, cancellationToken);
        ticket.Status = request.Status;

        await context.SaveChangesAsync(cancellationToken);

        return await GetResponseByIdAsync(id, cancellationToken);
    }

    public async Task<TicketResponse> ArchiveAsync(
        Guid id,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);

        var ticket = await FindTrackedAsync(id, user, cancellationToken);
        ticket.Status = TicketStatus.Closed;

        await context.SaveChangesAsync(cancellationToken);

        return await GetResponseByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(
        Guid id,
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);

        if (!user.IsAdmin)
            throw new ForbiddenException("Somente administradores podem excluir chamados.");

        var ticket = await context.Tickets.FindAsync([id], cancellationToken)
            ?? throw new NotFoundException($"Chamado {id} não encontrado.");

        context.Tickets.Remove(ticket);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> GetOpenCountAsync(
        UserContext user,
        CancellationToken cancellationToken = default)
    {
        await userStatusGuard.EnsureActiveAsync(user.UserId, cancellationToken);

        return await ScopedTickets(user)
            .CountAsync(t => t.Status == TicketStatus.Open, cancellationToken);
    }

    private IQueryable<Ticket> ScopedTickets(UserContext user)
    {
        var query = context.Tickets.AsNoTracking();
        return user.IsAdmin ? query : query.Where(t => t.UserId == user.UserId);
    }

    private async Task<Ticket> FindTrackedAsync(Guid id, UserContext user, CancellationToken cancellationToken)
    {
        var ticket = await context.Tickets.FindAsync([id], cancellationToken)
            ?? throw new NotFoundException($"Chamado {id} não encontrado.");

        if (!user.IsAdmin && ticket.UserId != user.UserId)
            throw new ForbiddenException("Você não tem permissão para alterar este chamado.");

        return ticket;
    }

    private async Task<TicketResponse> GetResponseByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        return await ProjectToResponse(context.Tickets.AsNoTracking())
            .FirstAsync(t => t.Id == id, cancellationToken);
    }

    private IQueryable<TicketResponse> ProjectToResponse(IQueryable<Ticket> query)
    {
        return query.Select(t => new TicketResponse
        {
            Id = t.Id,
            Title = t.Title,
            Description = t.Description,
            Priority = t.Priority,
            Status = t.Status,
            CreatedAt = t.CreatedAt,
            UserId = t.UserId,
            UserName = t.User.Name,
            IsHighPriority = t.Priority == TicketPriority.High,
            CommentCount = context.Comments.Count(c => c.TicketId == t.Id)
        });
    }

    private static void ValidateTicketFields(string title, string description, TicketPriority priority)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ValidationException("O título do chamado é obrigatório.");

        if (title.Trim().Length > 200)
            throw new ValidationException("O título deve ter no máximo 200 caracteres.");

        if (string.IsNullOrWhiteSpace(description))
            throw new ValidationException("A descrição do chamado é obrigatória.");

        if (!Enum.IsDefined(priority))
            throw new ValidationException("Prioridade inválida. Valores: Low, Medium, High.");
    }
}
