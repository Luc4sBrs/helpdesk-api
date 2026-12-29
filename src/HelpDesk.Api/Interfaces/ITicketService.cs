using HelpDesk.Api.DTOs.Common;
using HelpDesk.Api.DTOs.Tickets;

namespace HelpDesk.Api.Interfaces;

public interface ITicketService
{
    Task<IReadOnlyList<TicketResponse>> GetAllAsync(
        TicketFilterQuery filter,
        UserContext user,
        CancellationToken cancellationToken = default);

    Task<TicketResponse> GetByIdAsync(
        Guid id,
        UserContext user,
        CancellationToken cancellationToken = default);

    Task<TicketResponse> CreateAsync(
        TicketCreateRequest request,
        UserContext user,
        CancellationToken cancellationToken = default);

    Task<TicketResponse> UpdateAsync(
        Guid id,
        TicketUpdateRequest request,
        UserContext user,
        CancellationToken cancellationToken = default);

    Task<TicketResponse> UpdateStatusAsync(
        Guid id,
        TicketStatusUpdateRequest request,
        UserContext user,
        CancellationToken cancellationToken = default);

    Task<TicketResponse> ArchiveAsync(
        Guid id,
        UserContext user,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        Guid id,
        UserContext user,
        CancellationToken cancellationToken = default);

    Task<int> GetOpenCountAsync(
        UserContext user,
        CancellationToken cancellationToken = default);
}
