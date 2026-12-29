using HelpDesk.Api.Models.Enums;

namespace HelpDesk.Api.DTOs.Tickets;

public class TicketFilterQuery
{
    public TicketPriority? Priority { get; set; }
    public TicketStatus? Status { get; set; }
    public Guid? UserId { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool HighPriorityOnly { get; set; }
}
