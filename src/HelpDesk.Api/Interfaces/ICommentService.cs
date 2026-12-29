using HelpDesk.Api.DTOs.Comments;
using HelpDesk.Api.DTOs.Common;

namespace HelpDesk.Api.Interfaces;

public interface ICommentService
{
    Task<IReadOnlyList<CommentResponse>> GetByTicketAsync(
        Guid ticketId,
        UserContext user,
        CancellationToken cancellationToken = default);

    Task<CommentResponse> CreateAsync(
        Guid ticketId,
        CommentCreateRequest request,
        UserContext user,
        CancellationToken cancellationToken = default);
}
