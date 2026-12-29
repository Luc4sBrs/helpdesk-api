using HelpDesk.Api.Models.Enums;

namespace HelpDesk.Api.DTOs.Tickets;

public class TicketResponse
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public Guid UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public bool IsHighPriority { get; set; }
    public int CommentCount { get; set; }
}
