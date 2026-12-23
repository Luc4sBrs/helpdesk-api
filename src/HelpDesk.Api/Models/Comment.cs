namespace HelpDesk.Api.Models;

public class Comment
{
    public Guid Id { get; set; }
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Relacionamento com chamado
    public Guid TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;

    // Relacionamento com autor
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
}
