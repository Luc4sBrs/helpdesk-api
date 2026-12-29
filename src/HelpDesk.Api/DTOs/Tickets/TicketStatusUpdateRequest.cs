using System.ComponentModel.DataAnnotations;
using HelpDesk.Api.Models.Enums;

namespace HelpDesk.Api.DTOs.Tickets;

public class TicketStatusUpdateRequest
{
    [Required(ErrorMessage = "O status é obrigatório.")]
    [EnumDataType(typeof(TicketStatus), ErrorMessage = "Status inválido. Valores: Open, InProgress, Resolved, Closed.")]
    public TicketStatus Status { get; set; }
}
