using HelpDesk.Api.Models.Enums;

namespace HelpDesk.Api.Models;

public class Ticket
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Relacionamento com usuário responsável
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    // Relacionamentos
    public ICollection<Comment> Comments { get; set; } = new List<Comment>();
}
