using System.ComponentModel.DataAnnotations;

namespace HelpDesk.Api.DTOs.Comments;

public class CommentCreateRequest
{
    [Required(ErrorMessage = "O conteúdo do comentário é obrigatório.")]
    public string Content { get; set; } = string.Empty;
}
