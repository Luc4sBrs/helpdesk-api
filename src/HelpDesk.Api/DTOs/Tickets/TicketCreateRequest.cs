using System.ComponentModel.DataAnnotations;
using HelpDesk.Api.Models.Enums;

namespace HelpDesk.Api.DTOs.Tickets;

public class TicketCreateRequest
{
    [Required(ErrorMessage = "O título é obrigatório.")]
    [MaxLength(200, ErrorMessage = "O título deve ter no máximo 200 caracteres.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "A descrição é obrigatória.")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "A prioridade é obrigatória.")]
    [EnumDataType(typeof(TicketPriority), ErrorMessage = "Prioridade inválida. Valores: Low, Medium, High.")]
    public TicketPriority Priority { get; set; } = TicketPriority.Medium;

    /// <summary>
    /// Opcional para administradores; usuários comuns sempre abrem chamados para si.
    /// </summary>
    public Guid? UserId { get; set; }
}
